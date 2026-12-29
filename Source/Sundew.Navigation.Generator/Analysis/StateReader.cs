// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StateReader.cs" company="Sundews">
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
using Sundew.Navigation.Generator.Model;

/// <summary>
/// Reads the persisted members of a type.
/// </summary>
internal static class StateReader
{
    private const string CaptureState = "CaptureState";
    private const string RestoreState = "RestoreState";

    /// <summary>
    /// Determines whether a type has persisted members of its own.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="symbols">The known types.</param>
    /// <returns><c>true</c>, if it has.</returns>
    public static bool HasPersistedMembers(INamedTypeSymbol type, NavigationSymbols symbols)
    {
        return GetPersistedMembers(type, symbols).Any();
    }

    /// <summary>
    /// Gets the persisted members of a type, without those of its base types.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="symbols">The known types.</param>
    /// <returns>The members.</returns>
    public static IEnumerable<ISymbol> GetPersistedMembers(INamedTypeSymbol type, NavigationSymbols symbols)
    {
        return type.GetMembers().Where(x => x is IPropertySymbol or IFieldSymbol && !x.IsImplicitlyDeclared && NavigationSymbols.FindAttribute(x, symbols.Persist) != null);
    }

    /// <summary>
    /// Reads the persisted members of a type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="symbols">The known types.</param>
    /// <param name="report">Called for what is wrong.</param>
    /// <returns>The state, or <c>null</c> if nothing can be generated.</returns>
    public static StateModel? Read(INamedTypeSymbol type, NavigationSymbols symbols, Action<Diagnostic>? report)
    {
        if (!HasPersistedMembers(type, symbols))
        {
            return null;
        }

        var location = type.Locations.FirstOrDefault();
        if (type.TypeKind != TypeKind.Class)
        {
            report?.Invoke(Diagnostic.Create(Diagnostics.CannotExtendType, location, type.Name, "only a class can have persisted state"));
            return null;
        }

        if (type.GetMembers().Any(x => IsStateMethod(x, symbols) && !GeneratedCode.IsGenerated(x)))
        {
            report?.Invoke(Diagnostic.Create(Diagnostics.ImplementedByHand, location, type.Name, "it has [Persist] members and also implements IStateContributor by hand"));
            return null;
        }

        var typeModel = TypeReader.Read(type, report);
        var members = ReadMembers(type, symbols, report);
        var (isOverride, callsBase, problem) = ReadBase(type, symbols);
        if (problem != null)
        {
            report?.Invoke(Diagnostic.Create(Diagnostics.ImplementedByHand, location, type.Name, problem));
            return null;
        }

        var modifier = isOverride ? "override " : type.IsSealed ? string.Empty : "virtual ";
        return typeModel == null ? null : new StateModel(typeModel, new EquatableArray<MemberModel>(members), modifier, callsBase);
    }

    private static ImmutableArray<MemberModel> ReadMembers(INamedTypeSymbol type, NavigationSymbols symbols, Action<Diagnostic>? report)
    {
        var members = ImmutableArray.CreateBuilder<MemberModel>();
        foreach (var member in GetPersistedMembers(type, symbols))
        {
            var location = member.Locations.FirstOrDefault();
            if (member.IsStatic || member is IPropertySymbol { IsIndexer: true })
            {
                report?.Invoke(Diagnostic.Create(Diagnostics.CannotRestoreMember, location, member.Name, member.IsStatic ? "it is static, and state belongs to an instance" : "it is an indexer"));
                continue;
            }

            if (member is IPropertySymbol { GetMethod: null })
            {
                report?.Invoke(Diagnostic.Create(Diagnostics.CannotRestoreMember, location, member.Name, "it has no getter to read the state from"));
                continue;
            }

            var value = ValueReader.Read(member is IPropertySymbol property ? property.Type : ((IFieldSymbol)member).Type, true, symbols, out var problem, out var valueWithoutInitialValue);
            if (value == null)
            {
                report?.Invoke(valueWithoutInitialValue == null
                    ? Diagnostic.Create(Diagnostics.UnsupportedType, location, member.Name, problem)
                    : Diagnostic.Create(Diagnostics.NoInitialValue, location, member.Name, valueWithoutInitialValue.Name));
                continue;
            }

            var setterProblem = GetSetterProblem(member);
            if (setterProblem != null && value.Kind != ValueKind.Contributor && !value.CanFill)
            {
                report?.Invoke(Diagnostic.Create(Diagnostics.CannotRestoreMember, location, member.Name, setterProblem));
                continue;
            }

            members.Add(new MemberModel(member.Name, value, setterProblem == null));
        }

        return members.ToImmutable();
    }

    private static string? GetSetterProblem(ISymbol member)
    {
        return member switch
        {
            IPropertySymbol { SetMethod: null } => "it has no setter",
            IPropertySymbol { SetMethod.IsInitOnly: true } => "it can only be set while the object is created",
            IFieldSymbol { IsConst: true } or IFieldSymbol { IsReadOnly: true } => "it is read-only",
            _ => null,
        };
    }

    private static (bool IsOverride, bool CallsBase, string? Problem) ReadBase(INamedTypeSymbol type, NavigationSymbols symbols)
    {
        for (var current = type.BaseType; current != null; current = current.BaseType)
        {
            if (HasPersistedMembers(current, symbols) && NavigationSymbols.AreEqual(current.ContainingAssembly, type.ContainingAssembly))
            {
                return (true, true, null);
            }

            var methods = current.GetMembers().Where(x => IsStateMethod(x, symbols)).Cast<IMethodSymbol>().ToList();
            if (methods.Count > 0)
            {
                return methods.All(x => (x.IsVirtual || x.IsAbstract || x.IsOverride) && !x.IsSealed && x.DeclaredAccessibility == Accessibility.Public)
                    ? (true, !methods.Any(x => x.IsAbstract), null)
                    : (false, false, $"its base type '{current.Name}' implements IStateContributor with methods that are not public and virtual");
            }
        }

        return (false, false, null);
    }

    private static bool IsStateMethod(ISymbol member, NavigationSymbols symbols)
    {
        return member is IMethodSymbol method
            && (method.ExplicitInterfaceImplementations.Any(x => NavigationSymbols.AreEqual(x.ContainingType, symbols.StateContributor))
                || (method.Name == CaptureState && method.Parameters is [{ Type.Name: "ValueIdBuilder" }])
                || (method.Name == RestoreState && method.Parameters is [{ Type.Name: "ValueId" }, { Type.Name: "IFormatProvider" }]));
    }
}
