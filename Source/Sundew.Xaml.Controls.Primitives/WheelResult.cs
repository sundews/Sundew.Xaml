// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WheelResult.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

/// <summary>
/// What a page stack did with the wheel.
/// </summary>
public enum WheelResult
{
    /// <summary>
    /// The stack left the wheel alone, for a scroll viewer inside a page to use.
    /// </summary>
    NotHandled,

    /// <summary>
    /// The stack scrolled, or the wheel was part of a swipe that already did.
    /// </summary>
    Handled,

    /// <summary>
    /// A scroll viewer inside a page is at its end and does not chain, so nothing moved. The host handles the event
    /// and shows that the scroll viewer is at its end.
    /// </summary>
    BlockedAtNestedLimit,
}
