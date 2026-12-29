// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConstructorReader.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

/// <summary>
/// Writes the expression that creates a view model or a view.
/// </summary>
internal static class ConstructorReader
{
    /// <summary>
    /// Writes the expression.
    /// </summary>
    /// <param name="type">The type to create.</param>
    /// <param name="parametersType">The type of the route parameters, or <c>null</c>.</param>
    /// <param name="isViewModel">Whether what belongs to the entry can be passed on.</param>
    /// <param name="symbols">The known types.</param>
    /// <param name="problem">Why the type cannot be created.</param>
    /// <param name="usesParameters">Whether the constructor takes the route parameters.</param>
    /// <returns>The expression, or <c>null</c>.</returns>
    public static string? Read(INamedTypeSymbol type, ITypeSymbol? parametersType, bool isViewModel, NavigationSymbols symbols, out string? problem, out bool usesParameters)
    {
        problem = null;
        usesParameters = false;
        var constructors = type.InstanceConstructors
            .Where(x => symbols.IsAccessible(x) && !(type.IsRecord && x.Parameters is [{ } parameter] && NavigationSymbols.AreEqual(parameter.Type, type)))
            .OrderByDescending(x => x.Parameters.Length)
            .ToList();
        if (constructors.Count == 0)
        {
            problem = "it has no constructor that can be called";
            return null;
        }

        if (constructors.Count > 1 && constructors[0].Parameters.Length == constructors[1].Parameters.Length)
        {
            problem = $"it has more than one constructor with {constructors[0].Parameters.Length} parameters";
            return null;
        }

        var constructor = constructors[0];
        if (HasRequiredMembers(type) && !constructor.GetAttributes().Any(x => x.AttributeClass?.Name == "SetsRequiredMembersAttribute"))
        {
            problem = "it has required members";
            return null;
        }

        var arguments = new List<string>();
        foreach (var parameter in constructor.Parameters)
        {
            var argument = GetArgument(parameter, type, parametersType, isViewModel, symbols, out problem);
            if (problem != null)
            {
                return null;
            }

            if (argument != null)
            {
                usesParameters |= argument == "parameters";
                arguments.Add($"{Names.Identifier(parameter.Name)}: {argument}");
            }
        }

        return $"new {Names.Full(type)}({string.Join(", ", arguments)})";
    }

    /// <summary>
    /// Determines whether a type has members that have to be set when it is created.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><c>true</c>, if it has.</returns>
    public static bool HasRequiredMembers(INamedTypeSymbol type)
    {
        for (var current = type; current != null; current = current.BaseType)
        {
            if (current.GetMembers().Any(x => x is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true }))
            {
                return true;
            }
        }

        return false;
    }

    private static string? GetArgument(IParameterSymbol parameter, INamedTypeSymbol type, ITypeSymbol? parametersType, bool isViewModel, NavigationSymbols symbols, out string? problem)
    {
        problem = null;
        if (parameter.RefKind is RefKind.Ref or RefKind.Out)
        {
            problem = $"the parameter '{parameter.Name}' is passed by reference";
            return null;
        }

        if (isViewModel)
        {
            if (parametersType != null && NavigationSymbols.AreEqual(parameter.Type.WithNullableAnnotation(NullableAnnotation.None), parametersType.WithNullableAnnotation(NullableAnnotation.None)))
            {
                return "parameters";
            }

            if (NavigationSymbols.AreEqual(parameter.Type, symbols.NavigationScope))
            {
                return "scope";
            }

            if (NavigationSymbols.AreEqual(parameter.Type, symbols.Navigator))
            {
                return "scope.Navigator";
            }
        }

        if (NavigationSymbols.AreEqual(parameter.Type, symbols.ServiceProvider))
        {
            return "services";
        }

        // Generated code cannot ask for a keyed service, and must not pass another one instead.
        var isKeyed = parameter.GetAttributes().Any(x => x.AttributeClass?.Name == "FromKeyedServicesAttribute");
        if (isKeyed || !IsService(parameter.Type, symbols))
        {
            if (!parameter.IsOptional && !parameter.IsParams)
            {
                problem = isKeyed
                    ? $"the parameter '{parameter.Name}' is a keyed service"
                    : $"the parameter '{parameter.Name}' of the type '{parameter.Type.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)}' is not a service";
            }

            return null;
        }

        var serviceType = Names.Full(parameter.Type);
        return parameter.HasExplicitDefaultValue || parameter.Type.NullableAnnotation == NullableAnnotation.Annotated
            ? $"({serviceType}?)services.GetService(typeof({serviceType}))"
            : $"global::Sundew.Navigation.NavigationServices.GetRequired<{serviceType}>(services, typeof({Names.Full(type)}))";
    }

    private static bool IsService(ITypeSymbol type, NavigationSymbols symbols)
    {
        return type.IsReferenceType
            && type.TypeKind is TypeKind.Class or TypeKind.Interface or TypeKind.Delegate
            && type.SpecialType is not (SpecialType.System_String or SpecialType.System_Object)
            && !symbols.IsValueIdentifiable(type);
    }
}
