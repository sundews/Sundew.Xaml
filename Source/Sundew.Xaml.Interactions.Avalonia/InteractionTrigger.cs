// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InteractionTrigger.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

/// <summary>
/// What the user did to ask for a context menu or a tooltip.
/// </summary>
public enum InteractionTrigger
{
    /// <summary>
    /// A sideways swipe with a finger or a pen.
    /// </summary>
    Swipe,

    /// <summary>
    /// A right click, or a pen barrel button.
    /// </summary>
    RightClick,

    /// <summary>
    /// The context menu key or Shift+F10.
    /// </summary>
    ContextKey,

    /// <summary>
    /// A finger or a pen held still.
    /// </summary>
    Hold,

    /// <summary>
    /// A mouse or a pen in range hovering.
    /// </summary>
    Hover,

    /// <summary>
    /// Moving the keyboard focus onto the element.
    /// </summary>
    KeyboardFocus,
}
