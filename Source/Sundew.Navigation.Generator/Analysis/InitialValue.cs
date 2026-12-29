// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InitialValue.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

/// <summary>
/// Writes the expression for the value that a value read from text starts from.
/// </summary>
internal static class InitialValue
{
    private const int MaxDepth = 8;

    /// <summary>
    /// Writes the expression.
    /// </summary>
    /// <param name="type">The type of the value.</param>
    /// <param name="symbols">The known types.</param>
    /// <returns>The expression, or <c>null</c> if generated code cannot create a value.</returns>
    public static string? Create(ITypeSymbol type, NavigationSymbols symbols)
    {
        return Create(type, symbols, 0);
    }

    private static string? Create(ITypeSymbol type, NavigationSymbols symbols, int depth)
    {
        if (depth > MaxDepth || type is not INamedTypeSymbol namedType)
        {
            return null;
        }

        if (NavigationSymbols.FindAttribute(type, symbols.RouteParameters) != null)
        {
            return ParametersReader.FindConstructor(namedType, symbols) is { } constructor ? CreateParameters(namedType, constructor, symbols, depth) : null;
        }

        var defaultMember = type.GetMembers("Default").FirstOrDefault(x => x.IsStatic && symbols.IsAccessible(x) && x is IPropertySymbol { GetMethod: not null } or IFieldSymbol);
        if (NavigationSymbols.AreEqual((defaultMember as IPropertySymbol)?.Type ?? (defaultMember as IFieldSymbol)?.Type, type))
        {
            return $"{Names.Full(type)}.Default";
        }

        if (type.IsValueType)
        {
            return $"default({Names.Full(type)})";
        }

        return !type.IsAbstract && !ConstructorReader.HasRequiredMembers(namedType) && namedType.InstanceConstructors.Any(x => x.Parameters.IsEmpty && symbols.IsAccessible(x))
            ? $"new {Names.Full(type)}()"
            : null;
    }

    private static string? CreateParameters(INamedTypeSymbol type, IMethodSymbol constructor, NavigationSymbols symbols, int depth)
    {
        // What has a default value is left out, so the compiler fills it in.
        var arguments = constructor.Parameters
            .Where(x => !x.HasExplicitDefaultValue)
            .Select(x => $"{Names.Identifier(x.Name)}: {CreateMember(x.Type, symbols, depth)}");
        var initializers = GetProperties(type)
            .Where(x => x.IsRequired && !constructor.Parameters.Any(parameter => ParametersReader.IsNameOf(parameter, x)))
            .Select(x => $"{Names.Identifier(x.Name)} = {CreateMember(x.Type, symbols, depth)}")
            .ToList();
        return $"new {Names.Full(type)}({string.Join(", ", arguments)}){(initializers.Count == 0 ? string.Empty : $" {{ {string.Join(", ", initializers)} }}")}";
    }

    private static string CreateMember(ITypeSymbol type, NavigationSymbols symbols, int depth)
    {
        if (type.SpecialType == SpecialType.System_String && type.NullableAnnotation == NullableAnnotation.NotAnnotated)
        {
            return "string.Empty";
        }

        if (type.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T && type.NullableAnnotation != NullableAnnotation.Annotated)
        {
            if (symbols.IsValueIdentifiable(type) && Create(type, symbols, depth + 1) is { } value)
            {
                return value;
            }

            if (ValueReader.GetItemType(type) != null && ValueReader.CanCreateList(type))
            {
                return "[]";
            }

            if (type is INamedTypeSymbol { TypeArguments: { Length: 2 } typeArguments, Name: "IReadOnlyDictionary" or "IDictionary" or "Dictionary" })
            {
                return $"new global::System.Collections.Generic.Dictionary<{Names.Full(typeArguments[0])}, {Names.Full(typeArguments[1])}>()";
            }
        }

        return $"default({Names.Full(type)})!";
    }

    private static IEnumerable<IPropertySymbol> GetProperties(INamedTypeSymbol type)
    {
        for (var current = type; current != null; current = current.BaseType)
        {
            foreach (var property in current.GetMembers().OfType<IPropertySymbol>())
            {
                yield return property;
            }
        }
    }
}
