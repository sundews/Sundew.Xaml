// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ContactChange.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

/// <summary>
/// What a move of the contact changed.
/// </summary>
public enum ContactChange
{
    /// <summary>
    /// Nothing the platform has to act on.
    /// </summary>
    None,

    /// <summary>
    /// The contact became a swipe. The platform takes the pointer over, so that the element under it is no longer
    /// pressed and will not act when the contact is released, and closes any tooltip the contact opened.
    /// </summary>
    SwipeStarted,

    /// <summary>
    /// The swipe moved. The platform updates how far the element follows the contact.
    /// </summary>
    SwipeMoved,

    /// <summary>
    /// The contact is left to others from now on.
    /// </summary>
    Yielded,
}
