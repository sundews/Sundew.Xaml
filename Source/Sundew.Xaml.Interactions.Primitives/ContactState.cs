// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ContactState.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

/// <summary>
/// What a contact is taken to mean so far.
/// </summary>
public enum ContactState
{
    /// <summary>
    /// No contact is tracked.
    /// </summary>
    Idle,

    /// <summary>
    /// The contact is down and has neither moved past the slop nor been held long enough to ask for help. Released now,
    /// it is a tap, which the platform turns into the element's own action.
    /// </summary>
    Pressed,

    /// <summary>
    /// The contact moved sideways on an element with a context menu. Released past the swipe distance, it asks for the
    /// context menu; released short of it, nothing happens.
    /// </summary>
    Swiping,

    /// <summary>
    /// The contact was held still on an element with a tooltip, which is shown. Released now, it does nothing else, since
    /// a user who asked what an element does has not yet asked for it to be done.
    /// </summary>
    Helping,

    /// <summary>
    /// The contact was held still on an element that has an action of its own for a hold, which ran. The contact is the
    /// element's until it is released: moving it asks for nothing, and releasing it is no tap.
    /// </summary>
    Held,

    /// <summary>
    /// The contact means something this recognizer does not handle, such as a vertical pan of a list, and is left to
    /// the element that does.
    /// </summary>
    Yielded,
}
