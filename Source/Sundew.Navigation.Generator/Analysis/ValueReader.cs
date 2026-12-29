// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValueReader.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

using System.Linq;
using Microsoft.CodeAnalysis;
using Sundew.Navigation.Generator.Model;

/// <summary>
/// Decides how the type of a member is written and read.
/// </summary>
internal static class ValueReader
{
    /// <summary>
    /// Reads a type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="allowsState">Whether the type may have persisted state of its own.</param>
    /// <param name="symbols">The known types.</param>
    /// <param name="problem">Why the type is not supported.</param>
    /// <param name="valueWithoutInitialValue">The value that has no initial value to start from, which is a problem as well.</param>
    /// <returns>How it is written and read, or <c>null</c> if it cannot be.</returns>
    public static ValueModel? Read(ITypeSymbol type, bool allowsState, NavigationSymbols symbols, out string? problem, out ITypeSymbol? valueWithoutInitialValue)
    {
        problem = null;
        valueWithoutInitialValue = null;
        var nullability = Nullability.None;
        var valueType = type;
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
        {
            valueType = nullable.TypeArguments[0];
            nullability = Nullability.Struct;
        }
        else if (type.IsReferenceType && type.NullableAnnotation != NullableAnnotation.NotAnnotated)
        {
            nullability = Nullability.Reference;
        }

        if (allowsState && symbols.IsStateContributor(valueType))
        {
            if (valueType.IsReferenceType)
            {
                return new ValueModel(ValueKind.Contributor, Names.Full(valueType), nullability);
            }

            problem = $"'{Describe(valueType)}' is a struct, so its state would be restored into a copy";
            return null;
        }

        if (ReadItemKind(valueType, symbols) is { } kind)
        {
            string? initialValue = null;
            if (kind == ValueKind.Value && (nullability != Nullability.None || valueType.IsReferenceType))
            {
                initialValue = InitialValue.Create(valueType, symbols);
                if (initialValue == null && nullability != Nullability.None)
                {
                    valueWithoutInitialValue = valueType;
                    return null;
                }
            }

            return new ValueModel(kind, Names.Full(valueType), nullability, InitialValue: initialValue);
        }

        if (valueType is INamedTypeSymbol namedType && GetEntryTypes(namedType) is var (keyType, entryType))
        {
            return ReadDictionary(namedType, keyType, entryType, nullability, symbols, out problem, out valueWithoutInitialValue);
        }

        if (GetItemType(valueType) is { } itemType)
        {
            return ReadList(valueType, itemType, nullability, symbols, out problem, out valueWithoutInitialValue);
        }

        problem = $"'{Describe(valueType)}' is not a type that can be written as text and read back";
        return null;
    }

    /// <summary>
    /// Determines whether a new list of a type can be made with a collection expression.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><c>true</c>, if it can.</returns>
    public static bool CanCreateList(ITypeSymbol type)
    {
        return type switch
        {
            IArrayTypeSymbol { Rank: 1 } => true,
            { TypeKind: TypeKind.Interface } => type.OriginalDefinition.SpecialType is SpecialType.System_Collections_Generic_IEnumerable_T
                or SpecialType.System_Collections_Generic_IList_T
                or SpecialType.System_Collections_Generic_ICollection_T
                or SpecialType.System_Collections_Generic_IReadOnlyList_T
                or SpecialType.System_Collections_Generic_IReadOnlyCollection_T,
            INamedTypeSymbol namedType => type.GetAttributes().Any(x => x.AttributeClass is { Name: "CollectionBuilderAttribute" })
                || (!type.IsAbstract && IsCollection(type) && HasMethod(type, "Add", 1) && namedType.InstanceConstructors.Any(x => x.Parameters.IsEmpty && x.DeclaredAccessibility == Accessibility.Public)),
            _ => false,
        };
    }

    /// <summary>
    /// Gets the type of the items of a list.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The type of the items, or <c>null</c> if the type is not a list.</returns>
    public static ITypeSymbol? GetItemType(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array)
        {
            return array.ElementType;
        }

        if (type.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
        {
            return ((INamedTypeSymbol)type).TypeArguments[0];
        }

        var enumerables = type.AllInterfaces.Where(x => x.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T).ToList();
        return enumerables.Count == 1 ? enumerables[0].TypeArguments[0] : null;
    }

    private static ValueModel? ReadList(ITypeSymbol type, ITypeSymbol itemType, Nullability nullability, NavigationSymbols symbols, out string? problem, out ITypeSymbol? valueWithoutInitialValue)
    {
        problem = null;
        valueWithoutInitialValue = null;
        var canFill = !type.IsValueType && IsCollection(type) && (type.TypeKind == TypeKind.Interface || (HasMethod(type, "Add", 1) && HasMethod(type, "Clear", 0)));
        var canAssign = CanCreateList(type);
        if (!canFill && !canAssign)
        {
            problem = $"a list of the type '{Describe(type)}' cannot be made";
            return null;
        }

        ValueKind kind;
        string? initialValue = null;
        switch (ReadItemKind(itemType, symbols))
        {
            case ValueKind.Scalar:
                kind = ValueKind.Scalars;
                break;
            case ValueKind.Enum:
                kind = ValueKind.Enums;
                break;
            case ValueKind.Value:
                kind = ValueKind.Values;
                initialValue = InitialValue.Create(itemType, symbols);
                if (initialValue == null)
                {
                    valueWithoutInitialValue = itemType;
                    return null;
                }

                break;
            default:
                problem = symbols.IsStateContributor(itemType)
                    ? $"the items of the type '{Describe(itemType)}' have to be created before their state is restored, so implement IStateContributor by hand"
                    : $"its items are of the type '{Describe(itemType)}', which cannot be written as text and read back";
                return null;
        }

        var isImmutableArray = type.OriginalDefinition is INamedTypeSymbol { Name: "ImmutableArray", IsValueType: true };
        return new ValueModel(kind, Names.Full(itemType), nullability, InitialValue: initialValue, CanFill: canFill, CanAssign: canAssign, IsImmutableArray: isImmutableArray);
    }

    private static ValueModel? ReadDictionary(INamedTypeSymbol type, ITypeSymbol keyType, ITypeSymbol entryType, Nullability nullability, NavigationSymbols symbols, out string? problem, out ITypeSymbol? valueWithoutInitialValue)
    {
        problem = null;
        valueWithoutInitialValue = null;
        var name = type.OriginalDefinition.ToDisplayString();
        DictionaryTarget? target = name switch
        {
            "System.Collections.Generic.IReadOnlyDictionary<TKey, TValue>" => DictionaryTarget.ReadOnly,
            "System.Collections.Generic.IDictionary<TKey, TValue>" => DictionaryTarget.Mutable,
            "System.Collections.Generic.Dictionary<TKey, TValue>" => DictionaryTarget.WithComparer,
            _ => null,
        };
        var canFill = target == DictionaryTarget.Mutable
            || (type.AllInterfaces.Any(x => x.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.IDictionary<TKey, TValue>") && HasMethod(type, "Clear", 0));
        if (target == null && !canFill)
        {
            problem = $"a dictionary of the type '{Describe(type)}' cannot be made";
            return null;
        }

        if (ReadItemKind(keyType, symbols) != ValueKind.Scalar)
        {
            problem = $"its keys are of the type '{Describe(keyType)}', which does not implement IParsable<T>";
            return null;
        }

        ValueKind kind;
        string? initialValue = null;
        switch (ReadItemKind(entryType, symbols))
        {
            case ValueKind.Scalar:
                kind = ValueKind.ScalarDictionary;
                break;
            case ValueKind.Value:
                kind = ValueKind.ValueDictionary;
                initialValue = InitialValue.Create(entryType, symbols);
                if (initialValue == null)
                {
                    valueWithoutInitialValue = entryType;
                    return null;
                }

                break;
            default:
                problem = $"its values are of the type '{Describe(entryType)}', which cannot be read back from a dictionary";
                return null;
        }

        return new ValueModel(kind, Names.Full(entryType), nullability, Names.Full(keyType), initialValue, canFill, target != null, DictionaryTarget: target ?? DictionaryTarget.Mutable);
    }

    private static ValueKind? ReadItemKind(ITypeSymbol type, NavigationSymbols symbols)
    {
        // The order in which Sundew.Base.Identification looks at a value when it writes one.
        return type switch
        {
            { TypeKind: TypeKind.Enum } => ValueKind.Enum,
            _ when symbols.IsValueIdentifiable(type) => ValueKind.Value,
            _ when symbols.IsParsable(type) => ValueKind.Scalar,
            _ => null,
        };
    }

    private static (ITypeSymbol Key, ITypeSymbol Entry)? GetEntryTypes(INamedTypeSymbol type)
    {
        return GetItemType(type) is INamedTypeSymbol { Name: "KeyValuePair", TypeArguments: { Length: 2 } typeArguments } ? (typeArguments[0], typeArguments[1]) : null;
    }

    private static bool IsCollection(ITypeSymbol type)
    {
        return type is INamedTypeSymbol
            && (type.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_ICollection_T
                || type.AllInterfaces.Any(x => x.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_ICollection_T));
    }

    // Read-only collections implement the interfaces too, but hide the methods. Immutable ones return a new collection.
    private static bool HasMethod(ITypeSymbol type, string name, int parameterCount)
    {
        for (var current = type; current != null; current = current.BaseType)
        {
            if (current.GetMembers(name).OfType<IMethodSymbol>().Any(x => x is { IsStatic: false, DeclaredAccessibility: Accessibility.Public }
                && x.Parameters.Length == parameterCount
                && (x.ReturnsVoid || x.ReturnType.SpecialType == SpecialType.System_Boolean)))
            {
                return true;
            }
        }

        return false;
    }

    private static string Describe(ITypeSymbol type)
    {
        return type.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);
    }
}
