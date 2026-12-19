// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InteractionOutcome.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

/// <summary>
/// What the user asked for.
/// </summary>
public enum InteractionOutcome
{
    /// <summary>
    /// The commands of an element: its context menu or context flyout.
    /// </summary>
    ContextMenu,

    /// <summary>
    /// What an element is or does: its tooltip.
    /// </summary>
    ToolTip,

    /// <summary>
    /// The action an element has for a long swipe: the command in <see cref="Interactions.SwipeLeftCommandProperty"/> or
    /// <see cref="Interactions.SwipeRightCommandProperty"/>.
    /// </summary>
    SwipeAction,

    /// <summary>
    /// The action an element has for a hold: the command in <see cref="Interactions.HoldCommandProperty"/>.
    /// </summary>
    HoldAction,
}
