// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InteractionHost.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions.Internal;

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using SwipeDirection = Sundew.Xaml.Interactions.SwipeDirection;

/// <summary>
/// The interactions of one window or root view: in <see cref="InteractionMode.Unified"/>, the recognizer that turns touch
/// and pen into context requests and tooltips and the tooltips shown for the keyboard focus; in either mode, the
/// <see cref="Interactions.RecognizedEvent"/> for every way a context menu or a tooltip is asked for.
/// </summary>
internal sealed class InteractionHost : IDisposable
{
    private readonly Control root;
    private readonly InteractionMode mode;
    private readonly UnifiedInteractionRecognizer recognizer;
    private readonly HoverFilter hover;
    private Control? hoverToolTip;
    private TimeSpan? swipeElapsed;
    private bool isRaisingSwipeRequest;
    private TimeSpan pressTime;
    private TimeSpan? platformHoldElapsed;
    private IDisposable? pressAndHoldOverride;

    /// <summary>
    /// Initializes a new instance of the <see cref="InteractionHost"/> class.
    /// </summary>
    /// <param name="root">The element interactions are set on.</param>
    /// <param name="mode">How touch and pen ask for context menus and tooltips.</param>
    /// <param name="options">The distances and times gestures are told apart by.</param>
    public InteractionHost(Control root, InteractionMode mode, ContactRecognizerOptions options)
    {
        this.root = root;
        this.mode = mode;
        this.Help = new HelpPresenter();
        this.hover = new HoverFilter(options.Slop);

        // In both modes, for the actions of a long swipe; in the platform mode for nothing else.
        this.recognizer = new UnifiedInteractionRecognizer(this, root, mode, options);
        root.GestureRecognizers.Add(this.recognizer);
        if (mode == InteractionMode.Unified)
        {
            root.AddHandler(InputElement.GotFocusEvent, this.OnGotFocus);
            root.AddHandler(InputElement.LostFocusEvent, this.OnLostFocus);

            // Tunneling, so that the recognizer sees a move before the element it is over does, and a text box's menu
            // is placed before the text box opens it.
            root.AddHandler(InputElement.PointerMovedEvent, this.OnPreviewPointerMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
            root.AddHandler(InputElement.ContextRequestedEvent, this.OnPreviewContextRequested, RoutingStrategies.Tunnel);

            // A hold is the element's here; the platform's own press and hold would promise a right click.
            root.AttachedToVisualTree += this.OnAttachedToVisualTree;
            root.DetachedFromVisualTree += this.OnDetachedFromVisualTree;
            this.TurnOffPlatformPressAndHold();
        }

        root.AddHandler(InputElement.HoldingEvent, this.OnHolding, RoutingStrategies.Bubble, handledEventsToo: true);
        root.AddHandler(InputElement.ContextRequestedEvent, this.OnContextRequested, RoutingStrategies.Bubble, handledEventsToo: true);
        root.AddHandler(Interactions.RecognizedEvent, this.OnRecognized, RoutingStrategies.Bubble, handledEventsToo: true);

        // Tunneling and with handled events too, so that every press closes a tooltip a hold left open, whichever
        // element takes the press, as a press closes a tooltip shown for hovering.
        root.AddHandler(InputElement.PointerPressedEvent, this.OnPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    /// <summary>
    /// Gets the tooltips shown for a hold or for the keyboard focus.
    /// </summary>
    public HelpPresenter Help { get; }

    /// <summary>
    /// Raises a context request for a swipe, as a right click raises one.
    /// </summary>
    /// <param name="source">The element the swipe started on, from which the request bubbles.</param>
    /// <param name="e">The release that ended the swipe, which places the menu.</param>
    /// <param name="elapsed">How long the swipe took.</param>
    /// <returns><see langword="true"/> when something answered the request.</returns>
    public bool RequestContextMenu(Control source, PointerEventArgs e, TimeSpan elapsed)
    {
        var args = new ContextRequestedEventArgs(e);
        this.swipeElapsed = elapsed;
        this.isRaisingSwipeRequest = true;
        try
        {
            source.RaiseEvent(args);
        }
        finally
        {
            this.isRaisingSwipeRequest = false;
            this.swipeElapsed = null;
        }

        return args.Handled;
    }

    /// <summary>
    /// Runs the command an element has for a long swipe in <paramref name="direction"/>, after raising the
    /// <see cref="Interactions.RecognizedEvent"/> for it.
    /// </summary>
    /// <param name="target">The element that was swiped.</param>
    /// <param name="direction">The way it was swiped.</param>
    /// <param name="elapsed">How long the swipe took.</param>
    public void RunSwipeAction(Control target, SwipeDirection direction, TimeSpan elapsed)
    {
        // Looked up again, since the command or whether it can run may have changed while the finger was down.
        if (Interactions.GetRunnableSwipeCommand(target, direction) is not { } command)
        {
            return;
        }

        var parameter = target.DataContext;
        target.RaiseEvent(new InteractionRecognizedEventArgs(InteractionTrigger.Swipe, InteractionOutcome.SwipeAction, elapsed, direction));
        command.Execute(parameter);
    }

    /// <summary>
    /// Runs the command a hold of <paramref name="target"/> asked for.
    /// </summary>
    /// <param name="target">The element held.</param>
    /// <param name="elapsed">How long the contact was held.</param>
    public void RunHoldAction(Control target, TimeSpan elapsed)
    {
        // Looked up again, since the command or whether it can run may have changed while the finger was down.
        if (Interactions.GetRunnableHoldCommand(target) is not { } command)
        {
            return;
        }

        var parameter = target.DataContext;
        target.RaiseEvent(new InteractionRecognizedEventArgs(InteractionTrigger.Hold, InteractionOutcome.HoldAction, elapsed));
        command.Execute(parameter);
    }

    /// <summary>
    /// Raises the <see cref="Interactions.RecognizedEvent"/> for a tooltip the tooltip service showed for a hovering
    /// pointer, which is the only way a tooltip opens without a presenter.
    /// </summary>
    /// <param name="element">The element whose tooltip changed.</param>
    /// <param name="e">The change.</param>
    public static void OnToolTipIsOpenChanged(Control element, AvaloniaPropertyChangedEventArgs e)
    {
        // Read again, since a tooltip whose opening was canceled is closed again before this sees it open.
        if (e.GetNewValue<bool>() && ToolTip.GetIsOpen(element) && HelpPresenter.GetOpenedBy(element) == null)
        {
            element.RaiseEvent(new InteractionRecognizedEventArgs(InteractionTrigger.Hover, InteractionOutcome.ToolTip, null));
        }
    }

    /// <summary>
    /// Tells whether the tooltip of <paramref name="element"/> may open: always when it was asked for by a hold or the
    /// keyboard focus, and for hovering only when a person is believed to be hovering.
    /// </summary>
    /// <param name="element">The element whose tooltip is opening.</param>
    /// <returns><see langword="true"/> when the tooltip may open.</returns>
    public bool AllowsToolTip(Control element)
    {
        return HelpPresenter.GetOpenedBy(element) != null || this.hover.IsHoverBelieved;
    }

    /// <summary>
    /// Sees every pointer event the root sees, so that a cursor the platform moves to where a finger was lifted is not
    /// taken for a person hovering.
    /// </summary>
    /// <param name="e">The pointer event.</param>
    public void ObservePointer(PointerEventArgs e)
    {
        var position = e.GetPosition(this.root);
        var point = new ContactPoint(position.X, position.Y);
        switch (e.Pointer.Type)
        {
            case PointerType.Touch:
                this.hover.Finger(point);
                break;
            case PointerType.Pen:
                this.hover.Pen();
                break;
            case PointerType.Mouse when e is PointerPressedEventArgs:
                this.hover.MousePressed();
                break;
            case PointerType.Mouse when e.RoutedEvent == InputElement.PointerMovedEvent:
                this.hover.MouseMoved(point);
                break;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        this.root.AttachedToVisualTree -= this.OnAttachedToVisualTree;
        this.root.DetachedFromVisualTree -= this.OnDetachedFromVisualTree;
        this.pressAndHoldOverride?.Dispose();
        this.pressAndHoldOverride = null;
        this.Help.Close();
        this.recognizer.Abandon();
        this.root.GestureRecognizers.Remove(this.recognizer);

        this.root.RemoveHandler(InputElement.PointerMovedEvent, this.OnPreviewPointerMoved);
        this.root.RemoveHandler(InputElement.ContextRequestedEvent, this.OnPreviewContextRequested);
        this.root.RemoveHandler(InputElement.HoldingEvent, this.OnHolding);
        this.root.RemoveHandler(InputElement.ContextRequestedEvent, this.OnContextRequested);
        this.root.RemoveHandler(InputElement.GotFocusEvent, this.OnGotFocus);
        this.root.RemoveHandler(InputElement.LostFocusEvent, this.OnLostFocus);
        this.root.RemoveHandler(Interactions.RecognizedEvent, this.OnRecognized);
        this.root.RemoveHandler(InputElement.PointerPressedEvent, this.OnPointerPressed);
    }

    private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        this.TurnOffPlatformPressAndHold();
    }

    private void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        this.pressAndHoldOverride?.Dispose();
        this.pressAndHoldOverride = null;
    }

    private void TurnOffPlatformPressAndHold()
    {
        if (this.pressAndHoldOverride == null && TopLevel.GetTopLevel(this.root) is { } topLevel)
        {
            this.pressAndHoldOverride = WindowsPressAndHold.TurnOff(topLevel);
        }
    }

    private void OnHolding(object? sender, HoldingRoutedEventArgs e)
    {
        // A hold that nothing handles becomes a context request, which is how the platform opens context menus for touch.
        // In the unified mode a hold asks for help instead, and the recognizer answers it; handling it is what keeps the
        // menu shut. In the platform mode the request is the platform's, and is only told apart from a right click; the
        // finger that opened the menu is then no longer a swipe that may run an action.
        if (this.mode == InteractionMode.Platform)
        {
            if (e.HoldingState == HoldingState.Started)
            {
                this.platformHoldElapsed = InteractionClock.Now - this.pressTime;
                this.recognizer.Abandon();
            }

            return;
        }

        if (!e.Handled && e.PointerType != PointerType.Mouse && e.Source is Control source && !Interactions.IsLeftToPlatform(source, this.root))
        {
            e.Handled = true;
        }
    }

    private void OnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (!e.Handled || e.Source is not Control source)
        {
            return;
        }

        this.Help.Close();
        var holdElapsed = this.platformHoldElapsed;
        this.platformHoldElapsed = null;
        var trigger = (this.isRaisingSwipeRequest, holdElapsed != null) switch
        {
            (true, _) => InteractionTrigger.Swipe,
            (_, true) => InteractionTrigger.Hold,
            _ when e.TryGetPosition(null, out _) => InteractionTrigger.RightClick,
            _ => InteractionTrigger.ContextKey,
        };
        source.RaiseEvent(new InteractionRecognizedEventArgs(trigger, InteractionOutcome.ContextMenu, this.swipeElapsed ?? holdElapsed));
    }

    private void OnGotFocus(object? sender, FocusChangedEventArgs e)
    {
        // Only for focus moved by the keyboard: a click or a tap also focuses, and has a pointer to hover or hold with.
        if (e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional
            && e.Source is Control element
            && ToolTip.GetTip(element) != null)
        {
            this.Help.Open(element, InteractionTrigger.KeyboardFocus, null, PlacementMode.Bottom, null);
        }
    }

    private void OnLostFocus(object? sender, FocusChangedEventArgs e)
    {
        this.Help.CloseIfOpenedBy(InteractionTrigger.KeyboardFocus);
    }

    private void OnRecognized(object? sender, InteractionRecognizedEventArgs e)
    {
        if (e.Trigger == InteractionTrigger.Hover && e.Source is Control element)
        {
            this.hoverToolTip = element;
        }
    }

    private void OnPreviewContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        SelectionMenuPlacement.Apply(e);
    }

    private void OnPreviewPointerMoved(object? sender, PointerEventArgs e)
    {
        this.recognizer.PreviewPointerMoved(e);
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        this.pressTime = InteractionClock.Now;
        this.platformHoldElapsed = null;
        this.Help.Close();

        // The tooltip service closes a tooltip it showed for hovering when a mouse or a pen presses, but not when a
        // finger does, and it is not told when a pen hovering over a tablet is lifted away. Without this, a tooltip a pen
        // or a mouse left would stay while the user goes on with a finger.
        if (this.hoverToolTip is { } element)
        {
            this.hoverToolTip = null;
            if (ToolTip.GetIsOpen(element) && HelpPresenter.GetOpenedBy(element) == null)
            {
                element.ClearValue(ToolTip.IsOpenProperty);
            }
        }
    }
}
