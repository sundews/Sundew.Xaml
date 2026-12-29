// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TypeReader.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Sundew.Navigation.Generator.Model;

/// <summary>
/// Reads what is needed to declare another part of a type.
/// </summary>
internal static class TypeReader
{
    /// <summary>
    /// Reads a type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="report">Called for what is wrong.</param>
    /// <returns>The type, or <c>null</c> if it cannot have another part.</returns>
    public static TypeModel? Read(INamedTypeSymbol type, Action<Diagnostic>? report)
    {
        var declarations = ImmutableArray.CreateBuilder<string>();
        for (var current = type; current != null; current = current.ContainingType)
        {
            if (!IsPartial(current))
            {
                var problem = SymbolEqualityComparer.Default.Equals(current, type) ? "it is not partial" : $"it is inside '{current.Name}', which is not partial";
                report?.Invoke(Diagnostic.Create(Diagnostics.CannotExtendType, type.Locations.FirstOrDefault(), type.Name, problem));
                return null;
            }

            declarations.Insert(0, GetDeclaration(current));
        }

        return new TypeModel(Names.Namespace(type), new EquatableArray<string>(declarations.ToImmutable()), Names.Full(type), Names.Hint(type));
    }

    private static bool IsPartial(INamedTypeSymbol type)
    {
        return type.DeclaringSyntaxReferences.Any(x => x.GetSyntax() is TypeDeclarationSyntax declaration && declaration.Modifiers.Any(SyntaxKind.PartialKeyword));
    }

    private static string GetDeclaration(INamedTypeSymbol type)
    {
        var keyword = type switch
        {
            { TypeKind: TypeKind.Interface } => "interface",
            { IsRecord: true, IsValueType: true } => "record struct",
            { IsRecord: true } => "record",
            { IsValueType: true } => "struct",
            _ => "class",
        };
        var typeParameters = type.TypeParameters.Length == 0 ? string.Empty : $"<{string.Join(", ", type.TypeParameters.Select(x => Names.Identifier(x.Name)))}>";
        return $"partial {keyword} {Names.Identifier(type.Name)}{typeParameters}";
    }
}
