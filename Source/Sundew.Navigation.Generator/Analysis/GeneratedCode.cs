// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GeneratedCode.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

using System.Linq;
using Microsoft.CodeAnalysis;

/// <summary>
/// Marks and recognizes what this generator made, because the analyzer sees it together with what people wrote.
/// </summary>
internal static class GeneratedCode
{
    /// <summary>The name of the tool.</summary>
    public const string ToolName = "Sundew.Navigation.Generator";

    /// <summary>The attribute.</summary>
    public const string Attribute = $"[global::System.CodeDom.Compiler.GeneratedCode(\"{ToolName}\", \"1.0\")]";

    /// <summary>
    /// Determines whether a member was made by this generator.
    /// </summary>
    /// <param name="symbol">The member.</param>
    /// <returns><c>true</c>, if it was.</returns>
    public static bool IsGenerated(ISymbol symbol)
    {
        return symbol.GetAttributes().Any(x => x is { AttributeClass.Name: "GeneratedCodeAttribute", ConstructorArguments: { Length: 2 } arguments } && arguments[0].Value as string == ToolName);
    }
}
