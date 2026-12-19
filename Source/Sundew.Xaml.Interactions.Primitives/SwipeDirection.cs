// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SwipeDirection.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

/// <summary>
/// The way a swipe went. Both ways ask for the same context menu, so that the user does not have to remember one.
/// </summary>
public enum SwipeDirection
{
    /// <summary>
    /// Towards the left.
    /// </summary>
    Left,

    /// <summary>
    /// Towards the right.
    /// </summary>
    Right,
}
