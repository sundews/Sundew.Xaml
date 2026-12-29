// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RoutesEmitter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Emit;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Sundew.Navigation.Generator.Analysis;
using Sundew.Navigation.Generator.Model;

/// <summary>
/// Writes what registers the routes and views of an assembly, and the extensions an app calls.
/// </summary>
internal static class RoutesEmitter
{
    /// <summary>The namespace of the registrations.</summary>
    public const string RegistrationNamespace = "Sundew.Navigation.Generated";

    private const string Navigation = "global::Sundew.Navigation";
    private const string BrowsableNever = "[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]";

    /// <summary>
    /// Writes the registration, which other assemblies find by the attribute on this one.
    /// </summary>
    /// <param name="className">The name of the class.</param>
    /// <param name="routes">The routes.</param>
    /// <param name="views">The views.</param>
    /// <returns>The code.</returns>
    public static string EmitRegistration(string className, ImmutableArray<RouteModel> routes, ImmutableArray<ViewRegistration> views)
    {
        var writer = new CodeWriter();
        var withoutView = routes.Select(x => x.ViewModel).Except(views.Select(x => x.ViewModelType)).Select(x => $"typeof({x})");
        writer.Line($"[assembly: {Navigation}.GeneratedRoutes(typeof(global::{RegistrationNamespace}.{className}), new global::System.Type[] {{ {string.Join(", ", withoutView)} }})]");
        writer.Line();
        writer.Line($"namespace {RegistrationNamespace}");
        writer.Open();
        writer.Line("/// <summary>Registers the routes and the views of this assembly.</summary>");
        writer.Line(BrowsableNever);
        writer.Line(GeneratedCode.Attribute);
        writer.Line($"public static class {className}");
        writer.Open();
        EmitMethod(writer, "AddRoutes", "routes", routes.Select(GetRoute));
        writer.Line();
        EmitMethod(writer, "AddViews", "views", views.Select(x => $"builder.AddView<{x.ViewModelType}>(static services => {x.Creation});"));
        writer.Close();
        writer.Close();
        return writer.ToString();
    }

    /// <summary>
    /// Writes the extensions, which are only seen in this assembly.
    /// </summary>
    /// <param name="registrations">The names of the registrations, those of referenced assemblies first.</param>
    /// <returns>The code.</returns>
    public static string EmitExtensions(IReadOnlyCollection<string> registrations)
    {
        var writer = new CodeWriter();
        writer.Line("namespace Sundew.Navigation");
        writer.Open();
        writer.Line("/// <summary>Adds what was generated for the routes and views of this assembly and the ones it references.</summary>");
        writer.Line("[global::Microsoft.CodeAnalysis.Embedded]");
        writer.Line(GeneratedCode.Attribute);
        writer.Line("internal static class GeneratedNavigationExtensions");
        writer.Open();
        writer.Line("/// <summary>Adds every view model with a [Route] in this assembly and the ones it references.</summary>");
        EmitMethod(writer, "AddGeneratedRoutes", "builder", registrations.Select(x => $"{x}.AddRoutes(builder);"), true);
        writer.Line();
        writer.Line("/// <summary>Adds the views of those view models. A view of this assembly takes the place of one from a referenced assembly.</summary>");
        EmitMethod(writer, "AddGeneratedViews", "builder", registrations.Select(x => $"{x}.AddViews(builder);"), true);
        writer.Close();
        writer.Close();
        return writer.ToString();
    }

    private static void EmitMethod(CodeWriter writer, string name, string what, IEnumerable<string> statements, bool isExtension = false)
    {
        if (!isExtension)
        {
            writer.Line($"/// <summary>Adds the {what}.</summary>");
        }

        writer.Line($"public static {Navigation}.NavigationBuilder {name}({(isExtension ? "this " : string.Empty)}{Navigation}.NavigationBuilder builder)");
        writer.Open();
        foreach (var statement in statements)
        {
            writer.Line(statement);
        }

        writer.Line("return builder;");
        writer.Close();
    }

    private static string GetRoute(RouteModel route)
    {
        var name = Names.Literal(route.Name);
        var caching = $"{Navigation}.RouteCaching.{route.Caching}";
        if (route.Parameters == null)
        {
            var factory = route.Creation == null ? "null" : $"static (scope, services) => {route.Creation}";
            return $"builder.AddRoute<{route.ViewModel}>({name}, {factory}, {caching});";
        }

        var parametersFactory = route.Creation == null ? "null" : $"static (parameters, scope, services) => {route.Creation}";
        return $"builder.AddRoute<{route.ViewModel}, {route.Parameters}>({name}, {route.DefaultParameters}, {parametersFactory}, {caching}, null, [{string.Join(", ", route.RequiredParameters.Select(Names.Literal))}]);";
    }
}
