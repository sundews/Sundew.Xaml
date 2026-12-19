// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SwipeActions.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

using System;

/// <summary>
/// The ways an element can be swiped further than for its context menu to run an action right away, as a full swipe
/// archives a message in a mail app.
/// </summary>
[Flags]
public enum SwipeActions
{
    /// <summary>
    /// No action: a swipe either way only asks for the context menu.
    /// </summary>
    None = 0,

    /// <summary>
    /// An action for a long swipe to the left.
    /// </summary>
    Left = 1,

    /// <summary>
    /// An action for a long swipe to the right.
    /// </summary>
    Right = 2,
}
