// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationGenerator.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator;

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Sundew.Navigation.Generator.Analysis;
using Sundew.Navigation.Generator.Emit;
using Sundew.Navigation.Generator.Model;

/// <summary>
/// Implements persisted state and route parameters, and registers routes and views.
/// It reports nothing: <see cref="NavigationAnalyzer"/> does, from the same readers.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class NavigationGenerator : IIncrementalGenerator
{
    /// <summary>The tracking name of the persisted state.</summary>
    internal const string StateStep = "State";

    /// <summary>The tracking name of the route parameters.</summary>
    internal const string ParametersStep = "Parameters";

    /// <summary>The tracking name of the routes.</summary>
    internal const string RouteStep = "Routes";

    /// <summary>The tracking name of the registrations in referenced assemblies.</summary>
    internal const string ReferencesStep = "References";

    /// <summary>The tracking name of the views found by name.</summary>
    internal const string ViewStep = "Views";

    /// <summary>The tracking name of the components in .razor files.</summary>
    internal const string RazorStep = "Razor";

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static x => x.AddEmbeddedAttributeDefinition());

        var states = context.SyntaxProvider
            .ForAttributeWithMetadataName(NavigationSymbols.PersistAttribute, static (node, _) => node is PropertyDeclarationSyntax or VariableDeclaratorSyntax, ReadState)
            .Where(static x => x != null)
            .WithTrackingName(StateStep);
        context.RegisterSourceOutput(states, static (output, state) => AddSource(output, $"{state!.Type.HintName}.State.g.cs", StateEmitter.Emit(state)));

        var parameters = context.SyntaxProvider
            .ForAttributeWithMetadataName(NavigationSymbols.RouteParametersAttribute, static (node, _) => node is TypeDeclarationSyntax, ReadParameters)
            .Where(static x => x != null)
            .WithTrackingName(ParametersStep);
        context.RegisterSourceOutput(parameters, static (output, value) => AddSource(output, $"{value!.Type.HintName}.Parameters.g.cs", ParametersEmitter.Emit(value)));

        var routes = context.SyntaxProvider
            .ForAttributeWithMetadataName(NavigationSymbols.RouteAttribute, static (node, _) => node is TypeDeclarationSyntax, ReadRoute)
            .Where(static x => x != null)
            .Select(static (x, _) => x!)
            .WithTrackingName(RouteStep)
            .Collect();
        var razorComponents = context.AdditionalTextsProvider
            .Where(RazorReader.IsRazor)
            .Combine(context.AnalyzerConfigOptionsProvider)
            .Select(static (x, cancellationToken) => RazorReader.Read(x.Left, x.Right, cancellationToken))
            .Collect()
            .Combine(context.AnalyzerConfigOptionsProvider.Select(static (x, _) => RazorReader.GetRootNamespace(x)))
            .Select(static (x, _) => new EquatableArray<RazorComponent>(RazorReader.GetComponents(x.Left, x.Right)))
            .WithTrackingName(RazorStep);
        var views = context.CompilationProvider
            .Combine(routes)
            .Combine(razorComponents)
            .Select(static (x, cancellationToken) => new EquatableArray<ViewRegistration>(ReadViews(x.Left.Left, x.Left.Right, x.Right.AsImmutableArray(), cancellationToken)))
            .WithTrackingName(ViewStep);
        var className = context.CompilationProvider.Select(static (x, _) => Names.Sanitize(x.AssemblyName ?? string.Empty));
        context.RegisterSourceOutput(routes.Combine(views).Combine(className), static (output, x) =>
        {
            var ((routes, views), className) = x;
            if (routes.Length > 0 || views.Count > 0)
            {
                AddSource(output, "Routes.g.cs", RoutesEmitter.EmitRegistration(className, routes, views.AsImmutableArray()));
            }
        });

        var references = context.CompilationProvider.Select(ReadReferences).WithTrackingName(ReferencesStep);
        var registrations = references
            .Combine(routes.Combine(views).Select(static (x, _) => x.Left.Length > 0 || x.Right.Count > 0))
            .Combine(className)
            .Select(static (x, _) => GetRegistrations(x.Left.Left, x.Left.Right, x.Right));
        context.RegisterSourceOutput(registrations, static (output, x) =>
        {
            if (x is { } names)
            {
                AddSource(output, "GeneratedNavigationExtensions.g.cs", RoutesEmitter.EmitExtensions(names.AsImmutableArray()));
            }
        });
    }

    private static StateModel? ReadState(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        // A type is read once, for its first persisted member.
        var member = context.TargetSymbol is IPropertySymbol { PartialDefinitionPart: { } definition } ? definition : context.TargetSymbol;
        if (NavigationSymbols.Create(context.SemanticModel.Compilation) is not { } symbols || member.ContainingType is not { } type)
        {
            return null;
        }

        var isFirst = SymbolEqualityComparer.Default.Equals(StateReader.GetPersistedMembers(type, symbols).FirstOrDefault(), member);
        return isFirst ? StateReader.Read(type, symbols, null) : null;
    }

    private static ParametersModel? ReadParameters(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        return NavigationSymbols.Create(context.SemanticModel.Compilation) is { } symbols && context.TargetSymbol is INamedTypeSymbol type
            ? ParametersReader.Read(type, symbols, null)
            : null;
    }

    private static RouteModel? ReadRoute(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        return NavigationSymbols.Create(context.SemanticModel.Compilation) is { } symbols && context.TargetSymbol is INamedTypeSymbol type
            ? RouteReader.Read(type, symbols, null, cancellationToken)
            : null;
    }

    private static ImmutableArray<ViewRegistration> ReadViews(Compilation compilation, ImmutableArray<RouteModel> routes, ImmutableArray<RazorComponent> razorComponents, CancellationToken cancellationToken)
    {
        var views = routes.Select(x => x.View ?? FindRazorView(x, razorComponents)).OfType<ViewRegistration>().ToImmutableArray();
        if (NavigationSymbols.Create(compilation) is not { } symbols || !ViewFinder.IsEnabled(symbols))
        {
            return views;
        }

        var viewModels = ReferencedRoutes.Find(compilation, cancellationToken)
            .SelectMany(x => x.WithoutView)
            .Select(x => (Names.Full(x), x.Name, (Location?)null))
            .Concat(routes.Where(x => x is { View: null, UnknownView: null }).Select(x => (x.ViewModel, x.ViewModelName, (Location?)null)));
        return views.AddRange(ViewFinder.Find(viewModels, razorComponents, symbols, null, cancellationToken));
    }

    private static ViewRegistration? FindRazorView(RouteModel route, ImmutableArray<RazorComponent> razorComponents)
    {
        if (route.UnknownView is not { } name)
        {
            return null;
        }

        // The route can name the component with a part of its namespace.
        var components = razorComponents.Where(x => ("." + x.FullName.Replace("global::", string.Empty)).EndsWith("." + name, StringComparison.Ordinal)).ToList();
        return components.Count == 1 ? new ViewRegistration(route.ViewModel, ComponentCreation.Get(components[0].FullName)) : null;
    }

    private static EquatableArray<string>? ReadReferences(Compilation compilation, CancellationToken cancellationToken)
    {
        return NavigationSymbols.Create(compilation) == null
            ? null
            : new EquatableArray<string>(ReferencedRoutes.Find(compilation, cancellationToken).Select(x => Names.Full(x.Registration)).ToImmutableArray());
    }

    private static EquatableArray<string>? GetRegistrations(EquatableArray<string>? references, bool hasOwn, string className)
    {
        return references is { } names && hasOwn
            ? new EquatableArray<string>(names.AsImmutableArray().Add($"global::{RoutesEmitter.RegistrationNamespace}.{className}"))
            : references;
    }

    private static void AddSource(SourceProductionContext context, string hintName, string source)
    {
        context.AddSource(hintName, SourceText.From(source, Encoding.UTF8));
    }
}
