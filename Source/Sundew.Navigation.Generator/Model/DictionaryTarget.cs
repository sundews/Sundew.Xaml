// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DictionaryTarget.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Model;

/// <summary>
/// What a dictionary that was read has to be turned into.
/// </summary>
internal enum DictionaryTarget
{
    /// <summary>Nothing, the member takes any read-only dictionary.</summary>
    ReadOnly,

    /// <summary>A mutable dictionary.</summary>
    Mutable,

    /// <summary>A mutable dictionary with the comparer of the current one.</summary>
    WithComparer,
}
