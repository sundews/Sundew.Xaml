// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ContactRelease.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

/// <summary>
/// What releasing the contact asks for.
/// </summary>
public enum ContactRelease
{
    /// <summary>
    /// Nothing from this recognizer, either because it tracked no contact or because the contact was left to others.
    /// </summary>
    None,

    /// <summary>
    /// A tap, which the platform turns into the element's own action, as for a click.
    /// </summary>
    Tap,

    /// <summary>
    /// The context menu, as a right click asks for it.
    /// </summary>
    ContextMenu,

    /// <summary>
    /// The action of a swipe that went past the context menu, in the way of <see cref="ContactRecognizer.Direction"/>.
    /// </summary>
    SwipeAction,

    /// <summary>
    /// A swipe that was taken back short of the swipe distance, which asks for nothing.
    /// </summary>
    SwipeCanceled,

    /// <summary>
    /// The end of a hold that showed a tooltip. The tooltip stays a little longer, so that it can be read without the
    /// finger over it.
    /// </summary>
    HelpReleased,

    /// <summary>
    /// The end of a hold that ran the element's hold action, which asks for nothing more.
    /// </summary>
    HoldReleased,
}
