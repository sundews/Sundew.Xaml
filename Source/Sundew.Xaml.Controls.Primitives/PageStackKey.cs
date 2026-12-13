// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageStackKey.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

/// <summary>
/// The navigation keys a page stack handles.
/// </summary>
public enum PageStackKey
{
    /// <summary>
    /// One screen toward the end, through an oversized page or to the next page.
    /// </summary>
    PageDown,

    /// <summary>
    /// One screen toward the start, through an oversized page or to the previous page.
    /// </summary>
    PageUp,

    /// <summary>
    /// A small step toward the end.
    /// </summary>
    Down,

    /// <summary>
    /// A small step toward the start.
    /// </summary>
    Up,

    /// <summary>
    /// The first page.
    /// </summary>
    Home,

    /// <summary>
    /// The end of the last page.
    /// </summary>
    End,
}
