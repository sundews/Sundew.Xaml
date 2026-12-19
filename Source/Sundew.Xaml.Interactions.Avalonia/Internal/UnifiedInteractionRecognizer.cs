// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UnifiedInteractionRecognizer.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions.Internal;

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.GestureRecognizers;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SwipeDirection = Sundew.Xaml.Interactions.SwipeDirection;

/// <summary>
/// Turns a sideways swipe of a finger or a pen into a context request and a still hold into a tooltip, for every
/// element within the root it is added to. The decisions are the <see cref="ContactRecognizer"/>'s; this feeds it the
/// pointer and carries them out.
/// </summary>
/// <remarks>
/// Added to the root rather than to each element, so that an application needs to declare nothing per element. Being a
/// gesture recognizer, it sees a contact after any recognizer of an element inside the root, such as a scroll viewer
/// that pans, and the first of them to take the pointer wins: a list that pans sideways keeps its pan. A text box is the
/// exception: it drags its caret along in its own pointer handlers, which run before any recognizer, so a contact on a
/// text box is taken from it before it sees the contact move, and its own long press is turned off while it lasts.
/// In the platform mode the platform keeps its long press and text boxes keep everything; only a swipe towards an
/// element's action is followed. In the unified mode, an element that gives the hold to a command of its own has it run
/// instead of its tooltip shown.
/// </remarks>
internal sealed class UnifiedInteractionRecognizer : GestureRecognizer
{
    private readonly InteractionHost host;
    private readonly Control root;
    private readonly InteractionMode mode;
    private readonly ContactRecognizer contact;
    private IPointer? tracking;
    private Control? source;
    private Control? contextTarget;
    private Control? holdTarget;
    private IDisposable? holdTimer;
    private IDisposable? transformOverride;
    private IDisposable? holdingOverride;
    private bool isOverTextBox;
    private Point fingerPosition;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnifiedInteractionRecognizer"/> class.
    /// </summary>
    /// <param name="host">The interactions of the root.</param>
    /// <param name="root">The element interactions are enabled on.</param>
    /// <param name="mode">How touch and pen ask for context menus and tooltips.</param>
    /// <param name="options">The distances and times gestures are told apart by.</param>
    public UnifiedInteractionRecognizer(InteractionHost host, Control root, InteractionMode mode, ContactRecognizerOptions options)
    {
        this.host = host;
        this.mode = mode;
        this.root = root;
        this.contact = new ContactRecognizer(options);
    }

    /// <summary>
    /// Sees a move before the element under the contact does, so that a text box does not drag its caret along while the
    /// contact may still be a swipe. Handling the move hides it from the text box, but not from gesture recognizers.
    /// </summary>
    /// <param name="e">The move, tunneling.</param>
    public void PreviewPointerMoved(PointerEventArgs e)
    {
        if (e.Pointer == this.tracking && this.isOverTextBox)
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Lets go of the contact being followed, undoing what it changed.
    /// </summary>
    public void Abandon()
    {
        if (this.contact.State == ContactState.Helping)
        {
            this.host.Help.Close();
        }

        this.contact.Cancel();
        this.Reset();
        this.holdingOverride?.Dispose();
        this.holdingOverride = null;
    }

    /// <inheritdoc/>
    protected override void PointerPressed(PointerPressedEventArgs e)
    {
        this.host.ObservePointer(e);
        this.holdingOverride?.Dispose();
        this.holdingOverride = null;
        if (this.tracking != null)
        {
            // A second finger makes it a pinch or a two finger pan, which is not this recognizer's.
            this.Abandon();
            return;
        }

        // The mouse has a right button and a hover of its own. A pen pressed with its barrel button is a right click.
        if (e.Pointer.Type == PointerType.Mouse
            || !e.GetCurrentPoint(null).Properties.IsLeftButtonPressed
            || e.Source is not Control pressed
            || Interactions.IsLeftToPlatform(pressed, this.root))
        {
            return;
        }

        // A second press of a double tap is the text box's alone: it selects a word with it, extends the selection by
        // dragging on, and opens its menu when held. Following it as well would show a tooltip over that menu.
        // In the platform mode a text box is the platform's altogether.
        var isOverTextBox = pressed.FindAncestorOfType<TextBox>(includeSelf: true) != null;
        var isUnified = this.mode == InteractionMode.Unified;
        if (isOverTextBox && (e.ClickCount > 1 || !isUnified))
        {
            return;
        }

        this.contextTarget = Interactions.FindContextTarget(pressed, this.root);
        var hold = isUnified ? Interactions.FindHoldTarget(pressed, this.root) : null;
        this.holdTarget = hold?.Target;
        var now = InteractionClock.Now;
        var actions = this.contextTarget is { } swiped ? Interactions.GetSwipeActions(swiped) : SwipeActions.None;
        this.contact.Press(
            this.ToContactPoint(e),
            now,
            isUnified && this.contextTarget != null,
            hold?.Hold ?? ContactHold.None,
            actions,
            this.contextTarget?.Bounds.Width ?? 0);
        if (this.contact.State != ContactState.Pressed)
        {
            this.Reset();
            return;
        }

        this.tracking = e.Pointer;
        this.source = pressed;
        this.fingerPosition = e.GetPosition(this.root);

        this.isOverTextBox = isOverTextBox;
        if (isUnified && (e.Pointer.Captured ?? pressed) is InputElement held)
        {
            // In the unified mode a hold of a contact followed here is this recognizer's, so the platform's own hold is
            // turned off on the element it would hold: the one that has the pointer, which a text box gives to its
            // presenter. Otherwise it would start, and since the pointer is taken over at a hold, it would never see
            // the release that ends it; it would cancel it on whatever is pressed next, and a text box takes a canceled
            // hold for the start of a touch selection, in which a tap does not move the caret. It stays off until the
            // next press, as the platform's hold may come due after a short hold was released.
            this.holdingOverride = held.SetValue(InputElement.IsHoldingEnabledProperty, false, Avalonia.Data.BindingPriority.Animation);
        }

        if (this.contact.HoldDeadline is { } deadline)
        {
            this.holdTimer = DispatcherTimer.RunOnce(this.OnHoldElapsed, deadline - now);
        }
    }

    /// <inheritdoc/>
    protected override void PointerMoved(PointerEventArgs e)
    {
        this.host.ObservePointer(e);
        if (e.Pointer != this.tracking)
        {
            return;
        }

        this.fingerPosition = e.GetPosition(this.root);
        switch (this.contact.Move(this.ToContactPoint(e)))
        {
            case ContactChange.SwipeStarted:
                this.CancelHoldTimer();
                this.host.Help.Close();

                // Taking the pointer over releases the element it was pressed on, so that a button does not click when
                // the swipe ends on it, and stops any other recognizer from taking it.
                this.Capture(e.Pointer);
                this.UpdatePeek();
                e.Handled = true;
                break;
            case ContactChange.SwipeMoved:
                this.UpdatePeek();
                e.Handled = true;
                break;
            case ContactChange.Yielded:
                this.Reset();
                break;
        }
    }

    /// <inheritdoc/>
    protected override void PointerReleased(PointerReleasedEventArgs e)
    {
        this.host.ObservePointer(e);
        if (e.Pointer != this.tracking)
        {
            return;
        }

        var elapsed = this.contact.Elapsed(InteractionClock.Now);
        var release = this.contact.Release(this.ToContactPoint(e));
        var pressed = this.source;
        var swiped = this.contextTarget;
        this.Reset();
        switch (release)
        {
            case ContactRelease.ContextMenu when pressed != null:
                this.host.RequestContextMenu(pressed, e, elapsed);
                e.Handled = true;
                break;
            case ContactRelease.SwipeAction when swiped != null:
                this.host.RunSwipeAction(swiped, this.contact.Direction, elapsed);
                e.Handled = true;
                break;
            case ContactRelease.SwipeCanceled:
                e.Handled = true;
                break;
            case ContactRelease.HelpReleased:
                this.host.Help.Linger(this.contact.Options.HelpLinger);
                e.Handled = true;
                break;
            case ContactRelease.HoldReleased:
                e.Handled = true;
                break;
        }
    }

    /// <inheritdoc/>
    protected override void PointerCaptureLost(IPointer pointer)
    {
        if (pointer == this.tracking)
        {
            this.Abandon();
        }
    }

    private void OnHoldElapsed()
    {
        this.holdTimer = null;
        if (this.tracking is not { } pointer || this.holdTarget is not { } target)
        {
            return;
        }

        var now = InteractionClock.Now;
        var hold = this.contact.TryHold(now);
        if (hold == ContactHold.Action)
        {
            // Taken over first, so that the element held does not take the release for a tap: a row that a hold started
            // selecting is not opened as well when the finger is lifted.
            this.Capture(pointer);
            this.host.RunHoldAction(target, this.contact.Elapsed(now));
            return;
        }

        if (hold == ContactHold.None)
        {
            // A dispatcher timer may run a little before its time by the clock the contact is measured with.
            if (this.contact.HoldDeadline is { } deadline)
            {
                this.holdTimer = DispatcherTimer.RunOnce(this.OnHoldElapsed, deadline - now);
            }

            return;
        }

        var swipeHint = this.contextTarget != null ? Interactions.GetSwipeHint(target) : null;
        var finger = this.root.TranslatePoint(this.fingerPosition, target) ?? default;
        this.host.Help.OpenBesideFinger(target, InteractionTrigger.Hold, this.contact.Options.HoldDuration, finger, this.contact.Options.FingerClearance, swipeHint);

        // Taking the pointer over releases the element it was pressed on, so that a button the user asked about is not
        // clicked when the finger is lifted. Asking what something does is not asking for it to be done.
        this.Capture(pointer);
    }

    private void UpdatePeek()
    {
        if (this.contextTarget is not { } target)
        {
            return;
        }

        this.transformOverride?.Dispose();
        this.transformOverride = target.SetValue(
            Visual.RenderTransformProperty,
            new TranslateTransform(this.contact.PeekOffset, 0),
            Avalonia.Data.BindingPriority.Animation);
        Interactions.SetSwipeState(
            target,
            this.contact.Progress,
            isSwiping: true,
            this.contact.IsArmed,
            this.contact.IsActionArmed ? this.contact.Direction : null);
    }

    private void Reset()
    {
        this.CancelHoldTimer();
        this.transformOverride?.Dispose();
        this.transformOverride = null;
        this.isOverTextBox = false;
        if (this.contextTarget is { } target)
        {
            Interactions.SetSwipeState(target, 0, isSwiping: false, isArmed: false, armedAction: null);
        }

        this.tracking = null;
        this.source = null;
        this.contextTarget = null;
        this.holdTarget = null;
    }

    private void CancelHoldTimer()
    {
        this.holdTimer?.Dispose();
        this.holdTimer = null;
    }

    private ContactPoint ToContactPoint(PointerEventArgs e)
    {
        var position = e.GetPosition(this.root);
        return new ContactPoint(position.X, position.Y);
    }
}
