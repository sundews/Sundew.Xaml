// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Names.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// Writes names as they appear in code.
/// </summary>
internal static class Names
{
    private static readonly SymbolDisplayFormat NamespaceFormat = SymbolDisplayFormat.FullyQualifiedFormat.WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Omitted);

    /// <summary>
    /// Gets the name of a type with its namespace, without nullability.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The name.</returns>
    public static string Full(ITypeSymbol type)
    {
        return type.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    /// <summary>
    /// Gets the name of a namespace.
    /// </summary>
    /// <param name="symbol">A symbol in the namespace.</param>
    /// <returns>The name, empty for the global namespace.</returns>
    public static string Namespace(ISymbol symbol)
    {
        return symbol.ContainingNamespace is { IsGlobalNamespace: false } containingNamespace ? containingNamespace.ToDisplayString(NamespaceFormat) : string.Empty;
    }

    /// <summary>
    /// Escapes a name that is a keyword.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The identifier.</returns>
    public static string Identifier(string name)
    {
        return SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(name) != SyntaxKind.None ? "@" + name : name;
    }

    /// <summary>
    /// Writes a text as a literal.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The literal.</returns>
    public static string Literal(string text)
    {
        return SymbolDisplay.FormatLiteral(text, true);
    }

    /// <summary>
    /// Makes an identifier of any text.
    /// </summary>
    /// <param name="text">The text, such as the name of an assembly.</param>
    /// <returns>The identifier.</returns>
    public static string Sanitize(string text)
    {
        var builder = new StringBuilder(text.Length + 1);
        if (text.Length == 0 || !SyntaxFacts.IsIdentifierStartCharacter(text[0]))
        {
            builder.Append('_');
        }

        foreach (var character in text)
        {
            builder.Append(SyntaxFacts.IsIdentifierPartCharacter(character) ? character : '_');
        }

        return builder.ToString();
    }

    /// <summary>
    /// Gets the name of the file that is generated for a type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The name without an extension.</returns>
    public static string Hint(INamedTypeSymbol type)
    {
        var names = type.ToDisplayString(NamespaceFormat);
        return new string(names.Select(x => x switch { '<' => '{', '>' => '}', _ when char.IsLetterOrDigit(x) || x is '.' or '_' or ',' => x, _ => '-' }).ToArray());
    }
}
