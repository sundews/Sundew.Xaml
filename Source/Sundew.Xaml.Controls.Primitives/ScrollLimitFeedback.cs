// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ScrollLimitFeedback.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

/// <summary>
/// The feedback shown on a scroll viewer inside a page when the wheel reaches its end and does not chain on to the
/// page stack, so that the user can see why nothing moves.
/// </summary>
public enum ScrollLimitFeedback
{
    /// <summary>
    /// No feedback.
    /// </summary>
    None,

    /// <summary>
    /// The scrollbar is shown, a glow in the accent color lights up the end of it that was reached, and the thumb is
    /// squashed against that end as if pushed against a wall. Each push makes it stronger, up to a cap, and it fades
    /// once the pushing stops. The content does not move.
    /// </summary>
    Scrollbar,
}
