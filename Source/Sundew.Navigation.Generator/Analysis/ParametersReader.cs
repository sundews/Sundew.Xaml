// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ParametersReader.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Sundew.Navigation.Generator.Model;

/// <summary>
/// Reads a type with the RouteParametersAttribute.
/// </summary>
internal static class ParametersReader
{
    /// <summary>
    /// Reads a type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="symbols">The known types.</param>
    /// <param name="report">Called for what is wrong.</param>
    /// <returns>The parameters, or <c>null</c> if nothing can be generated.</returns>
    public static ParametersModel? Read(INamedTypeSymbol type, NavigationSymbols symbols, Action<Diagnostic>? report)
    {
        var location = type.Locations.FirstOrDefault();
        if (type.IsAbstract || type.IsStatic)
        {
            report?.Invoke(Diagnostic.Create(Diagnostics.CannotExtendType, location, type.Name, "it is abstract or static, so it cannot be created"));
            return null;
        }

        if (type.GetMembers().Any(x => IsImplementation(x) && !GeneratedCode.IsGenerated(x)))
        {
            report?.Invoke(Diagnostic.Create(Diagnostics.ImplementedByHand, location, type.Name, "it has [RouteParameters] and also implements IValueIdentifiable<T> by hand"));
            return null;
        }

        var typeModel = TypeReader.Read(type, report);
        if (typeModel == null || FindConstructor(type, symbols) is not { } constructor)
        {
            return null;
        }

        var isComplete = true;
        var members = ImmutableArray.CreateBuilder<MemberModel>();
        var properties = GetProperties(type);
        foreach (var parameter in constructor.Parameters)
        {
            var property = properties.FirstOrDefault(x => IsNameOf(parameter, x));
            if (property is not { GetMethod: not null } || !NavigationSymbols.AreEqual(property.Type, parameter.Type))
            {
                report?.Invoke(Diagnostic.Create(Diagnostics.NoPropertyForParameter, parameter.Locations.FirstOrDefault() ?? location, type.Name, $"there is no property of the same type for the constructor parameter '{parameter.Name}'"));
                isComplete = false;
                continue;
            }

            isComplete &= Add(property, parameter);
        }

        foreach (var property in properties)
        {
            var isSettable = property is { DeclaredAccessibility: Accessibility.Public, GetMethod: not null, SetMethod: { } setMethod } && symbols.Compilation.IsSymbolAccessibleWithin(setMethod, type);
            if (isSettable && !constructor.Parameters.Any(x => IsNameOf(x, property)))
            {
                isComplete &= Add(property, null);
            }
        }

        return isComplete ? new ParametersModel(typeModel, new EquatableArray<MemberModel>(members.ToImmutable())) : null;

        bool Add(IPropertySymbol property, IParameterSymbol? parameter)
        {
            var memberLocation = parameter?.Locations.FirstOrDefault() ?? property.Locations.FirstOrDefault() ?? location;
            var value = ValueReader.Read(property.Type, false, symbols, out var problem, out var valueWithoutInitialValue);
            if (value is { CanAssign: false })
            {
                problem = "a collection of its type cannot be made";
                value = null;
            }

            if (value == null)
            {
                report?.Invoke(valueWithoutInitialValue == null
                    ? Diagnostic.Create(Diagnostics.UnsupportedType, memberLocation, property.Name, problem)
                    : Diagnostic.Create(Diagnostics.NoInitialValue, memberLocation, property.Name, valueWithoutInitialValue.Name));
                return false;
            }

            members.Add(new MemberModel(property.Name, value, true, parameter?.Name));
            return true;
        }
    }

    /// <summary>
    /// Gets the names of the parameters that have no default value and cannot be null, so a link has to have them.
    /// A list may be left out, because that means an empty one.
    /// </summary>
    /// <param name="type">The type of the parameters.</param>
    /// <param name="symbols">The known types.</param>
    /// <returns>The names.</returns>
    public static ImmutableArray<string> GetRequiredNames(INamedTypeSymbol type, NavigationSymbols symbols)
    {
        if (NavigationSymbols.FindAttribute(type, symbols.RouteParameters) == null || FindConstructor(type, symbols) is not { } constructor)
        {
            return ImmutableArray<string>.Empty;
        }

        return GetProperties(type)
            .Where(property => constructor.Parameters.FirstOrDefault(x => IsNameOf(x, property)) is { } parameter ? !parameter.HasExplicitDefaultValue : property.IsRequired)
            .Where(x => ValueReader.Read(x.Type, false, symbols, out _, out _) is { Nullability: Nullability.None, IsCollection: false })
            .Select(x => x.Name)
            .ToImmutableArray();
    }

    /// <summary>
    /// Finds the constructor that creates a value: the primary one, or the one with the most parameters.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="symbols">The known types.</param>
    /// <returns>The constructor, or <c>null</c>.</returns>
    public static IMethodSymbol? FindConstructor(INamedTypeSymbol type, NavigationSymbols symbols)
    {
        var constructors = type.InstanceConstructors
            .Where(x => !(x.Parameters is [{ } parameter] && NavigationSymbols.AreEqual(parameter.Type, type)) && symbols.IsAccessible(x))
            .ToList();
        return constructors.FirstOrDefault(x => x.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax() is TypeDeclarationSyntax))
            ?? constructors.OrderByDescending(x => x.Parameters.Length).FirstOrDefault();
    }

    /// <summary>
    /// Determines whether a constructor parameter sets a property.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="property">The property.</param>
    /// <returns><c>true</c>, if the names say so.</returns>
    public static bool IsNameOf(IParameterSymbol parameter, IPropertySymbol property)
    {
        return string.Equals(parameter.Name, property.Name, StringComparison.OrdinalIgnoreCase);
    }

    private static List<IPropertySymbol> GetProperties(INamedTypeSymbol type)
    {
        var properties = new List<IPropertySymbol>();
        for (var current = type; current != null; current = current.BaseType)
        {
            // The properties of a base type come first, as they do in its own text.
            properties.InsertRange(0, current.GetMembers().OfType<IPropertySymbol>().Where(x => x is { IsStatic: false, IsIndexer: false, ExplicitInterfaceImplementations.IsEmpty: true, Name: not "EqualityContract" }
                && properties.All(property => property.Name != x.Name)).ToList());
        }

        return properties;
    }

    private static bool IsImplementation(ISymbol member)
    {
        return member switch
        {
            IMethodSymbol { AssociatedSymbol: not null } => false,
            IMethodSymbol { ExplicitInterfaceImplementations: [{ ContainingType.Name: "IValueIdentifiable" or "IIdentifiable" }, ..] } => true,
            IPropertySymbol { ExplicitInterfaceImplementations: [{ ContainingType.Name: "IValueIdentifiable" or "IIdentifiable" }, ..] } => true,
            IMethodSymbol { IsStatic: true, Name: "From", Parameters: [_, { Type.Name: "ValueId" }, { Type.Name: "IFormatProvider" }] } => true,
            _ => false,
        };
    }
}
