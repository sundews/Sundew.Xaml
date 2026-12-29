// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Nullability.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Model;

/// <summary>
/// Whether a value can be null.
/// </summary>
internal enum Nullability
{
    /// <summary>It cannot.</summary>
    None,

    /// <summary>It is a reference that can be null.</summary>
    Reference,

    /// <summary>It is a <see cref="System.Nullable{T}"/>.</summary>
    Struct,
}
