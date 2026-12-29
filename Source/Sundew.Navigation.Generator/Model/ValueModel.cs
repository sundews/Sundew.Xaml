// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValueModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Model;

/// <summary>
/// How a member is written and read.
/// </summary>
/// <param name="Kind">The kind.</param>
/// <param name="Type">The type without its nullability, or the type of the items.</param>
/// <param name="Nullability">Whether the member can be null.</param>
/// <param name="KeyType">The type of the keys of a dictionary.</param>
/// <param name="InitialValue">The expression a value, or an item, starts from when there is no current one.</param>
/// <param name="CanFill">Whether a collection can be cleared and filled.</param>
/// <param name="CanAssign">Whether a new collection can be made for the member.</param>
/// <param name="IsImmutableArray">Whether the member is an ImmutableArray, whose default value has no items to write.</param>
/// <param name="DictionaryTarget">What a dictionary is turned into.</param>
internal sealed record ValueModel(
    ValueKind Kind,
    string Type,
    Nullability Nullability,
    string? KeyType = null,
    string? InitialValue = null,
    bool CanFill = false,
    bool CanAssign = true,
    bool IsImmutableArray = false,
    DictionaryTarget DictionaryTarget = DictionaryTarget.ReadOnly)
{
    /// <summary>
    /// Gets a value indicating whether the member is a list or a dictionary.
    /// </summary>
    public bool IsCollection => this.Kind >= ValueKind.Scalars;

    /// <summary>
    /// Gets a value indicating whether the member is a dictionary.
    /// </summary>
    public bool IsDictionary => this.Kind >= ValueKind.ScalarDictionary;
}
