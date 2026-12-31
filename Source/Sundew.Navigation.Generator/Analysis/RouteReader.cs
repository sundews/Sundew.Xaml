// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RouteReader.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Sundew.Navigation.Generator.Model;

/// <summary>
/// Reads a type with the RouteAttribute.
/// </summary>
internal static class RouteReader
{
    /// <summary>
    /// Reads a type.
    /// </summary>
    /// <param name="type">The type of the view model.</param>
    /// <param name="symbols">The known types.</param>
    /// <param name="report">Called for what is wrong.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The route, or <c>null</c> if nothing can be generated.</returns>
    public static RouteModel? Read(INamedTypeSymbol type, NavigationSymbols symbols, Action<Diagnostic>? report, CancellationToken cancellationToken)
    {
        if (NavigationSymbols.FindAttribute(type, symbols.Route) is not { ConstructorArguments: [{ Value: string name }, ..] } attribute)
        {
            return null;
        }

        var location = type.Locations.FirstOrDefault();
        var isValid = RouteName.IsValid(name);
        if (!isValid)
        {
            report?.Invoke(Diagnostic.Create(Diagnostics.InvalidRouteName, attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ?? location, name));
        }

        if (GetTypeProblem(type, symbols) is { } typeProblem)
        {
            report?.Invoke(Diagnostic.Create(Diagnostics.NotRoutable, location, type.Name, typeProblem));
            return null;
        }

        var parametersTypes = type.AllInterfaces
            .Where(x => NavigationSymbols.AreEqual(x.OriginalDefinition, symbols.RoutableWithParameters))
            .Select(x => x.TypeArguments[0])
            .ToList();
        if (parametersTypes.Count > 1)
        {
            report?.Invoke(Diagnostic.Create(Diagnostics.NotRoutable, location, type.Name, "it implements IRoutable<TParameters> more than once"));
            return null;
        }

        var parametersType = parametersTypes.FirstOrDefault();
        string? defaultParameters = null;
        var requiredParameters = ImmutableArray<string>.Empty;
        if (parametersType != null)
        {
            defaultParameters = InitialValue.Create(parametersType, symbols);
            if (defaultParameters == null)
            {
                report?.Invoke(Diagnostic.Create(Diagnostics.NoInitialValue, location, type.Name, parametersType.Name));
                isValid = false;
            }
            else if (parametersType is INamedTypeSymbol namedParametersType)
            {
                requiredParameters = ParametersReader.GetRequiredNames(namedParametersType, symbols);
            }
        }

        string? creation = null;
        if (!GetNamedArgument(attribute, "CustomFactory", false))
        {
            creation = ConstructorReader.Read(type, parametersType, true, symbols, out var problem, out var usesParameters);
            if (creation == null)
            {
                report?.Invoke(Diagnostic.Create(Diagnostics.CannotCreateViewModel, location, type.Name, problem));
                isValid = false;
            }
            else if (parametersType != null && !usesParameters)
            {
                report?.Invoke(Diagnostic.Create(Diagnostics.ParametersNotUsed, location, type.Name, parametersType.Name));
            }
        }

        var viewType = GetNamedArgument<INamedTypeSymbol?>(attribute, "View", null);
        var view = viewType == null ? null : ReadView(Names.Full(type), viewType, symbols, location, report);
        var unknownView = viewType is { TypeKind: TypeKind.Error } ? viewType.ToDisplayString() : null;
        return isValid
            ? new RouteModel(name, Names.Full(type), type.Name, parametersType == null ? null : Names.Full(parametersType), defaultParameters, new EquatableArray<string>(requiredParameters), GetCaching(attribute), creation, view, unknownView)
            : null;
    }

    /// <summary>
    /// Reads a view.
    /// </summary>
    /// <param name="viewModelType">The name of the type of the view model.</param>
    /// <param name="viewType">The type of the view.</param>
    /// <param name="symbols">The known types.</param>
    /// <param name="location">Where to report what is wrong.</param>
    /// <param name="report">Called for what is wrong.</param>
    /// <returns>The view, or <c>null</c> if nothing can be generated.</returns>
    public static ViewRegistration? ReadView(string viewModelType, INamedTypeSymbol viewType, NavigationSymbols symbols, Location? location, Action<Diagnostic>? report)
    {
        string? problem;
        if (viewType.TypeKind == TypeKind.Error)
        {
            // The compiler reports it.
            return null;
        }

        if (viewType is not { TypeKind: TypeKind.Class, IsAbstract: false, IsStatic: false } || viewType.IsUnboundGenericType)
        {
            problem = "it is not a class that can be created";
        }
        else if (viewType.AllInterfaces.Any(x => NavigationSymbols.AreEqual(x, symbols.Component)))
        {
            // Blazor creates the component, so all that counts is that it takes the view model.
            if (TakesViewModel(viewType, symbols))
            {
                return new ViewRegistration(viewModelType, ComponentCreation.Get(Names.Full(viewType)));
            }

            problem = $"it has no [Parameter] named {ComponentCreation.ViewModelParameter}";
        }
        else if (ConstructorReader.Read(viewType, null, false, symbols, out problem, out _) is { } creation)
        {
            return new ViewRegistration(viewModelType, creation);
        }

        report?.Invoke(Diagnostic.Create(Diagnostics.CannotCreateView, location, viewType.Name, problem));
        return null;
    }

    private static bool TakesViewModel(INamedTypeSymbol viewType, NavigationSymbols symbols)
    {
        for (var type = viewType; type != null; type = type.BaseType)
        {
            if (type.GetMembers(ComponentCreation.ViewModelParameter).Any(x => x is IPropertySymbol { SetMethod: not null } && NavigationSymbols.FindAttribute(x, symbols.ComponentParameter) != null))
            {
                return true;
            }
        }

        return false;
    }

    private static string? GetTypeProblem(INamedTypeSymbol type, NavigationSymbols symbols)
    {
        for (var current = type; current != null; current = current.ContainingType)
        {
            if (current.TypeParameters.Length > 0)
            {
                return "it is generic, so there is no single type to create";
            }
        }

        return type switch
        {
            { IsStatic: true } or { IsAbstract: true } => "it is abstract or static",
            _ when !symbols.IsAccessible(type) => "generated code cannot access it, so make it internal or public",
            _ when !type.AllInterfaces.Any(x => NavigationSymbols.AreEqual(x, symbols.Routable)) => "it does not implement IRoutable or IRoutable<TParameters>",
            _ => null,
        };
    }

    private static string GetCaching(AttributeData attribute)
    {
        var argument = attribute.NamedArguments.FirstOrDefault(x => x.Key == "Caching").Value;
        return argument is { Kind: TypedConstantKind.Enum, Type: { } type }
            ? type.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(x => x.HasConstantValue && Equals(x.ConstantValue, argument.Value))?.Name ?? "Default"
            : "Default";
    }

    private static TValue GetNamedArgument<TValue>(AttributeData attribute, string name, TValue defaultValue)
    {
        return attribute.NamedArguments.FirstOrDefault(x => x.Key == name).Value is { Kind: not TypedConstantKind.Array, Value: TValue value } ? value : defaultValue;
    }
}
