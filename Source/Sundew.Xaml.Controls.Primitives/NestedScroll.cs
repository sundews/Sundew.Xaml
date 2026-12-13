// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NestedScroll.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

/// <summary>
/// What a scroll viewer inside a page, under the pointer, makes of the wheel.
/// </summary>
public enum NestedScroll
{
    /// <summary>
    /// No scroll viewer inside the page is involved, or the ones there pass the wheel on: the stack handles it.
    /// </summary>
    None,

    /// <summary>
    /// A scroll viewer inside the page scrolls.
    /// </summary>
    CanScroll,

    /// <summary>
    /// A scroll viewer inside the page is at its end and does not pass the wheel on, so nothing moves.
    /// </summary>
    AtLimit,
}
