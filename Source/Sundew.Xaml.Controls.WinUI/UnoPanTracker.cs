// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UnoPanTracker.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;
using System.Collections.Generic;

/// <summary>
/// Recognizes a touch pan of the page stack's scroll viewer on Uno, which raises no direct manipulation events, by
/// what the scroll viewer reports and by the touch contacts the stack sees. Knows nothing of Uno, so that it can be
/// tested without a UI.
/// </summary>
/// <remarks>
/// A pan starts with an intermediate view the stack did not ask for and ends with the final view. A scroll viewer
/// that takes a contact over for a pan cancels it, and the release then goes to the pan rather than to the stack: the
/// final view, reported when the finger lifts and any inertia has run out, is what says the pan is over.
/// </remarks>
internal sealed class UnoPanTracker
{
    /// <summary>
    /// How long after a scrollbar arrow or track click the scroll viewer may still report its own animation of that
    /// click, which Uno runs for at most 475 ms. Those views are not a pan, unless a contact is taken over meanwhile.
    /// </summary>
    public static readonly TimeSpan ScrollBarAnimationTime = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// How long a touch contact may rest without the view moving before the pan is taken as over anyway. Only a guard
    /// against a scroll viewer that never reports the final view of a pan, which would leave the stack free scrolling.
    /// </summary>
    public static readonly TimeSpan MaxContactRest = TimeSpan.FromSeconds(5);

    // The touch contacts pressed on the stack and not released, any of which may be panning it.
    private readonly HashSet<uint> contacts = new();

    // The contacts a scroll viewer took over for a pan: their release will not be seen, and the end of the pan stands
    // for it. Kept per contact, so that forgetting them does not forget a finger that is still down and seen.
    private readonly HashSet<uint> takenOverContacts = new();
    private TimeSpan? scrollBarStepTime;
    private TimeSpan lastPanView;

    /// <summary>
    /// Gets a value indicating whether the scroll viewer is being panned.
    /// </summary>
    public bool IsPanning { get; private set; }

    /// <summary>
    /// Gets a value indicating whether a touch contact may be down on the stack.
    /// </summary>
    public bool HasContact => this.contacts.Count > 0;

    /// <summary>
    /// A touch contact was pressed on the stack.
    /// </summary>
    /// <param name="id">The pointer.</param>
    public void OnContactPressed(uint id)
    {
        if (!this.IsPanning)
        {
            // Contacts taken over by a pan of a scroll viewer inside a page, whose release was never seen.
            this.ForgetTakenOverContacts();
        }

        this.contacts.Add(id);
    }

    /// <summary>
    /// A touch contact was released over the stack.
    /// </summary>
    /// <param name="id">The pointer.</param>
    public void OnContactReleased(uint id)
    {
        this.contacts.Remove(id);
        this.takenOverContacts.Remove(id);
    }

    /// <summary>
    /// A touch contact was canceled, as a scroll viewer does when it takes the contact over for a pan. It is still down.
    /// </summary>
    /// <param name="id">The pointer.</param>
    public void OnContactCanceled(uint id)
    {
        // A pan is starting, so the views that follow are that pan, not the animation of an earlier scrollbar click.
        this.scrollBarStepTime = null;
        if (this.contacts.Contains(id))
        {
            this.takenOverContacts.Add(id);
        }
    }

    /// <summary>
    /// The stack stepped for a click on its scrollbar's arrow or track, which the scroll viewer animates too.
    /// </summary>
    /// <param name="now">The time.</param>
    public void OnScrollBarStep(TimeSpan now) => this.scrollBarStepTime = now;

    /// <summary>
    /// Tells whether a view the scroll viewer reported starts a pan.
    /// </summary>
    /// <param name="isIntermediate">Whether more views are to follow.</param>
    /// <param name="isForeign">Whether the view is somewhere the stack did not ask for.</param>
    /// <param name="isThumbDragging">Whether the scrollbar thumb is being dragged, which scrolls freely already.</param>
    /// <param name="now">The time.</param>
    /// <returns><c>true</c> if a pan started.</returns>
    public bool TryStart(bool isIntermediate, bool isForeign, bool isThumbDragging, TimeSpan now)
    {
        if (this.IsPanning || !isIntermediate || !isForeign || isThumbDragging || this.IsScrollBarAnimating(now))
        {
            return false;
        }

        this.IsPanning = true;
        this.lastPanView = now;
        return true;
    }

    /// <summary>
    /// Tells whether a view the scroll viewer reported ends the pan: the final view does.
    /// </summary>
    /// <param name="isIntermediate">Whether more views are to follow.</param>
    /// <param name="now">The time.</param>
    /// <returns><c>true</c> if the pan ended.</returns>
    public bool TryEndOnView(bool isIntermediate, TimeSpan now)
    {
        if (!this.IsPanning)
        {
            return false;
        }

        if (isIntermediate)
        {
            this.lastPanView = now;
            return false;
        }

        this.End();
        return true;
    }

    /// <summary>
    /// Tells whether the pan is over when the view has not moved for the settle delay. It is not while a contact rests
    /// on the stack, for up to <see cref="MaxContactRest"/>: a finger held still mid-pan must not have the page snap
    /// away under it.
    /// </summary>
    /// <param name="now">The time.</param>
    /// <returns><c>true</c> if the pan ended; <c>false</c> if it goes on, or there is none.</returns>
    public bool TryEndOnSettle(TimeSpan now)
    {
        if (!this.IsPanning || (this.HasContact && now - this.lastPanView < MaxContactRest))
        {
            return false;
        }

        this.End();
        return true;
    }

    /// <summary>
    /// Forgets the pan and the contacts, when the stack leaves the tree.
    /// </summary>
    public void Reset()
    {
        this.IsPanning = false;
        this.scrollBarStepTime = null;
        this.contacts.Clear();
        this.takenOverContacts.Clear();
    }

    private bool IsScrollBarAnimating(TimeSpan now) =>
        this.scrollBarStepTime is { } stepTime && now - stepTime < ScrollBarAnimationTime;

    private void End()
    {
        this.IsPanning = false;

        // The pan is over, so the fingers that drove it have lifted, unseen.
        this.ForgetTakenOverContacts();
    }

    private void ForgetTakenOverContacts()
    {
        this.contacts.ExceptWith(this.takenOverContacts);
        this.takenOverContacts.Clear();
    }
}
