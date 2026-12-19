// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InteractionMode.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

/// <summary>
/// How touch and pen ask for context menus and tooltips within an element, which an application may leave to its users.
/// </summary>
public enum InteractionMode
{
    /// <summary>
    /// As the platform has them: a long press opens the context menu and touch has no tooltips. A long swipe still runs an
    /// element's swipe commands, since the platform has no gesture of its own for them, and Interactions reports what was
    /// asked for through the <see cref="Interactions.RecognizedEvent"/>.
    /// </summary>
    Platform,

    /// <summary>
    /// A sideways swipe opens the context menu, as quickly as a right click, and a hold shows the tooltip, as hovering
    /// does. Text boxes take part too: a hold no longer selects a word and a drag no longer moves the caret, which a tap,
    /// the caret handle and a double tap still do.
    /// </summary>
    Unified,
}
