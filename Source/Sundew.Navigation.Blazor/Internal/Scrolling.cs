// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Scrolling.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Internal;

/// <summary>
/// Where the document is scrolled to.
/// </summary>
internal enum Scrolling
{
    /// <summary>It stays, because the page is the same.</summary>
    Stay,

    /// <summary>To the top, for a new page.</summary>
    Top,

    /// <summary>To where the entry was left.</summary>
    Restore,
}
