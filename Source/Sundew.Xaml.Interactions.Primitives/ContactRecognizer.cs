// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ContactRecognizer.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

using System;

/// <summary>
/// Tells what one touch or pen contact means: a tap, a sideways swipe that asks for the context menu, or a still hold
/// that asks for help. Knows nothing of any UI framework, so that it can be tested without one.
/// </summary>
/// <remarks>
/// <para>
/// A mouse has a button for the context menu and a pointer that hovers for a tooltip. A finger has neither, so this
/// gives each of them a gesture that matches how it is used. The context menu is asked for to act, so it gets a swipe,
/// which is fast and needs no waiting. A tooltip is asked for to learn, by a user who is already moving slowly, so it
/// gets the hold, whose wait costs that user little. A double tap is not used, since a tap already acts.
/// </para>
/// <para>
/// An element may also have an action for a long swipe, as a mail app archives a message swiped all the way across.
/// The two share the swipe by its length: a short swipe asks for the menu, and a swipe that goes on past a detent, where
/// the element resists, runs the action.
/// </para>
/// <para>
/// Where the menu is left to the platform's long press, a swipe asks for no menu, and is only made on an element that
/// has an action for it: the element follows the contact all the way to the action, with no detent on the way.
/// </para>
/// <para>
/// A hold that showed a tooltip may still turn into a swipe: having read what an element does, the user can go on to
/// its menu without lifting the finger.
/// </para>
/// <para>
/// An element may give the hold to an action of its own instead, as a mail app starts selecting messages with it. The
/// hold then runs that action rather than showing the tooltip, and the contact is the element's until it is lifted: it
/// turns into no swipe, and its release is no tap.
/// </para>
/// </remarks>
public sealed class ContactRecognizer
{
    private ContactPoint pressPoint;
    private TimeSpan pressTime;
    private bool canSwipe;
    private bool canSwipeForMenu;
    private ContactHold hold;
    private SwipeActions actions;
    private double actionDistance;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactRecognizer"/> class.
    /// </summary>
    /// <param name="options">The distances and times to tell gestures apart by.</param>
    public ContactRecognizer(ContactRecognizerOptions options)
    {
        this.Options = options;
    }

    /// <summary>
    /// Gets the distances and times gestures are told apart by.
    /// </summary>
    public ContactRecognizerOptions Options { get; }

    /// <summary>
    /// Gets what the contact is taken to mean so far.
    /// </summary>
    public ContactState State { get; private set; }

    /// <summary>
    /// Gets how far the contact has moved sideways since it was pressed, negative to the left, while it is a swipe.
    /// </summary>
    public double SwipeOffset { get; private set; }

    /// <summary>
    /// Gets the way the swipe goes.
    /// </summary>
    public SwipeDirection Direction => this.SwipeOffset < 0 ? SwipeDirection.Left : SwipeDirection.Right;

    /// <summary>
    /// Gets a value indicating whether releasing the contact now asks for the context menu.
    /// </summary>
    public bool IsArmed => this.State == ContactState.Swiping
        && this.canSwipeForMenu
        && Math.Abs(this.SwipeOffset) >= this.Options.SwipeDistance
        && !this.IsActionArmed;

    /// <summary>
    /// Gets a value indicating whether releasing the contact now runs the action for the way it is swiped.
    /// </summary>
    public bool IsActionArmed => this.State == ContactState.Swiping
        && this.HasAction(this.Direction)
        && Math.Abs(this.SwipeOffset) >= this.actionDistance;

    /// <summary>
    /// Gets how far the swipe is towards the swipe distance, from 0 to 1.
    /// </summary>
    public double Progress => this.State == ContactState.Swiping
        ? Math.Min(1, Math.Abs(this.SwipeOffset) / this.Options.SwipeDistance)
        : 0;

    /// <summary>
    /// Gets how far the element follows the swipe. It follows the contact up to the swipe distance and resists beyond it,
    /// so that the user can feel where the menu is armed. Where there is an action that way, it resists only for the
    /// detent and then follows again, towards the action.
    /// </summary>
    public double PeekOffset
    {
        get
        {
            if (this.State != ContactState.Swiping)
            {
                return 0;
            }

            var options = this.Options;
            if (!this.canSwipeForMenu)
            {
                // No menu to stop at: towards an action the element follows, and the other way it only gives a little.
                var distance = Math.Abs(this.SwipeOffset);
                return ContactMath.CopySign(this.HasAction(this.Direction) ? distance : distance * options.OvershootFactor, this.SwipeOffset);
            }

            var beyond = Math.Abs(this.SwipeOffset) - options.SwipeDistance;
            var followed = beyond <= 0
                ? options.SwipeDistance + beyond
                : !this.HasAction(this.Direction) || beyond <= options.SwipeActionDetent
                    ? options.SwipeDistance + (beyond * options.OvershootFactor)
                    : options.SwipeDistance + (options.SwipeActionDetent * options.OvershootFactor) + beyond - options.SwipeActionDetent;
            return ContactMath.CopySign(followed, this.SwipeOffset);
        }
    }

    /// <summary>
    /// Gets how far past the detent the swipe is towards running the action for its way, from 0 to 1, or 0 when there is
    /// no action that way.
    /// </summary>
    public double ActionProgress
    {
        get
        {
            if (this.State != ContactState.Swiping || !this.HasAction(this.Direction))
            {
                return 0;
            }

            var start = this.canSwipeForMenu ? this.Options.SwipeDistance + this.Options.SwipeActionDetent : this.Options.SwipeDistance;
            return ContactMath.Clamp((Math.Abs(this.SwipeOffset) - start) / (this.actionDistance - start), 0, 1);
        }
    }

    /// <summary>
    /// Gets when the contact asks for help or for the element's hold action if it is still held still, or
    /// <see langword="null"/> when it cannot.
    /// </summary>
    public TimeSpan? HoldDeadline => this.State == ContactState.Pressed && this.hold != ContactHold.None
        ? this.pressTime + this.Options.HoldDuration
        : null;

    /// <summary>
    /// Gets how long the contact has been down at <paramref name="time"/>.
    /// </summary>
    /// <param name="time">The time to measure to.</param>
    /// <returns>The time since the contact was pressed.</returns>
    public TimeSpan Elapsed(TimeSpan time) => time - this.pressTime;

    /// <summary>
    /// A contact was pressed. Any contact tracked before is forgotten.
    /// </summary>
    /// <param name="point">Where it was pressed.</param>
    /// <param name="time">When it was pressed.</param>
    /// <param name="canSwipeForMenu">Whether the element under it has a context menu a swipe can ask for.</param>
    /// <param name="canHelp">Whether the element under it has a tooltip a hold can show.</param>
    public void Press(ContactPoint point, TimeSpan time, bool canSwipeForMenu, bool canHelp)
    {
        this.Press(point, time, canSwipeForMenu, canHelp ? ContactHold.Help : ContactHold.None, SwipeActions.None, 0);
    }

    /// <summary>
    /// A contact was pressed on an element that may have actions for a long swipe. Any contact tracked before is
    /// forgotten.
    /// </summary>
    /// <param name="point">Where it was pressed.</param>
    /// <param name="time">When it was pressed.</param>
    /// <param name="canSwipeForMenu">Whether a short swipe asks for the context menu of the element under it; not where
    /// the element has none, nor where the menu is left to the platform's long press.</param>
    /// <param name="hold">What a hold of the element under it asks for.</param>
    /// <param name="actions">The ways the element has an action for a long swipe.</param>
    /// <param name="width">The width of the element, which the distance to its actions is measured by.</param>
    public void Press(ContactPoint point, TimeSpan time, bool canSwipeForMenu, ContactHold hold, SwipeActions actions, double width)
    {
        var options = this.Options;
        this.actions = actions;
        this.actionDistance = Math.Max(
            Math.Min(width * options.SwipeActionFraction, options.SwipeActionMaxDistance),
            (options.SwipeDistance * 2) + options.SwipeActionDetent);
        this.pressPoint = point;
        this.pressTime = time;
        this.canSwipeForMenu = canSwipeForMenu;
        this.canSwipe = canSwipeForMenu || actions != SwipeActions.None;
        this.hold = hold;
        this.SwipeOffset = 0;
        this.State = this.canSwipe || hold != ContactHold.None ? ContactState.Pressed : ContactState.Yielded;
    }

    /// <summary>
    /// The contact moved.
    /// </summary>
    /// <param name="point">Where it is now.</param>
    /// <returns>What the move changed.</returns>
    public ContactChange Move(ContactPoint point)
    {
        var deltaX = point.X - this.pressPoint.X;
        var deltaY = point.Y - this.pressPoint.Y;
        switch (this.State)
        {
            case ContactState.Pressed:
            case ContactState.Helping:
                if (Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY)) <= this.Options.Slop)
                {
                    return ContactChange.None;
                }

                if (this.canSwipe && Math.Abs(deltaX) >= this.Options.DirectionRatio * Math.Abs(deltaY))
                {
                    this.State = ContactState.Swiping;
                    this.SwipeOffset = deltaX;
                    return ContactChange.SwipeStarted;
                }

                if (this.State == ContactState.Helping)
                {
                    // The tooltip stays while the finger wanders over it; only a swipe or the release ends it.
                    return ContactChange.None;
                }

                this.State = ContactState.Yielded;
                return ContactChange.Yielded;

            case ContactState.Swiping:
                // Only the sideways part counts, so that a swipe that drifts up or down still arms the menu.
                this.SwipeOffset = deltaX;
                return ContactChange.SwipeMoved;

            default:
                return ContactChange.None;
        }
    }

    /// <summary>
    /// Takes the contact as a hold if it has been held still until <paramref name="time"/>.
    /// </summary>
    /// <param name="time">The time now.</param>
    /// <returns>What the hold asks for: the tooltip or the element's hold action, which are to be shown or run now, or
    /// <see cref="ContactHold.None"/> when the contact is not a hold, or not yet.</returns>
    public ContactHold TryHold(TimeSpan time)
    {
        if (this.HoldDeadline is { } deadline && time >= deadline)
        {
            this.State = this.hold == ContactHold.Action ? ContactState.Held : ContactState.Helping;
            return this.hold;
        }

        return ContactHold.None;
    }

    /// <summary>
    /// The contact was released.
    /// </summary>
    /// <param name="point">Where it was released.</param>
    /// <returns>What the release asks for.</returns>
    public ContactRelease Release(ContactPoint point)
    {
        if (this.State == ContactState.Swiping)
        {
            this.SwipeOffset = point.X - this.pressPoint.X;
        }

        var release = this.State switch
        {
            ContactState.Pressed => ContactRelease.Tap,
            ContactState.Swiping when this.IsActionArmed => ContactRelease.SwipeAction,
            ContactState.Swiping when this.IsArmed => ContactRelease.ContextMenu,
            ContactState.Swiping => ContactRelease.SwipeCanceled,
            ContactState.Helping => ContactRelease.HelpReleased,
            ContactState.Held => ContactRelease.HoldReleased,
            _ => ContactRelease.None,
        };

        this.State = ContactState.Idle;
        return release;
    }

    /// <summary>
    /// Gets a value indicating whether the element has an action for a long swipe in <paramref name="direction"/>.
    /// </summary>
    /// <param name="direction">The way.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    public bool HasAction(SwipeDirection direction)
    {
        return (this.actions & (direction == SwipeDirection.Left ? SwipeActions.Left : SwipeActions.Right)) != 0;
    }

    /// <summary>
    /// The contact was taken over by someone else, such as a list that started panning, or lost.
    /// </summary>
    public void Cancel()
    {
        this.State = ContactState.Idle;
        this.SwipeOffset = 0;
    }
}
