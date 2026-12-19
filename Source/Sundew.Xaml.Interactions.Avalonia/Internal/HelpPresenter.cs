// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HelpPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions.Internal;

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

/// <summary>
/// Shows the tooltips that the tooltip service does not: those asked for by a hold or by the keyboard focus, which it
/// only shows for a hovering pointer. One at a time, as with hovering.
/// </summary>
internal sealed class HelpPresenter
{
    private static readonly AttachedProperty<InteractionTrigger?> OpenedByProperty =
        AvaloniaProperty.RegisterAttached<HelpPresenter, Control, InteractionTrigger?>("OpenedBy");

    private Control? current;
    private InteractionTrigger currentTrigger;
    private IDisposable? placementOverride;
    private IDisposable? placementCallbackOverride;
    private IDisposable? tipOverride;
    private IDisposable? linger;

    /// <summary>
    /// Gets the element whose tooltip is shown, if any.
    /// </summary>
    public Control? Current => this.current;

    /// <summary>
    /// Gets what showed the tooltip of an element, or <see langword="null"/> when it was not shown by a presenter, as
    /// when the tooltip service shows it for a hovering pointer.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The trigger.</returns>
    public static InteractionTrigger? GetOpenedBy(Control element) => element.GetValue(OpenedByProperty);

    /// <summary>
    /// Shows the tooltip of <paramref name="target"/> at <paramref name="placement"/>, and closes any other it shows.
    /// </summary>
    /// <param name="target">The element.</param>
    /// <param name="trigger">What the user did to ask for it.</param>
    /// <param name="elapsed">How long that took, when known.</param>
    /// <param name="placement">Where to show it.</param>
    /// <param name="swipeHint">A line to add that tells the element can be swiped, or <see langword="null"/>.</param>
    public void Open(Control target, InteractionTrigger trigger, TimeSpan? elapsed, PlacementMode placement, string? swipeHint)
    {
        this.Show(target, trigger, elapsed, swipeHint, placement, null);
    }

    /// <summary>
    /// Shows the tooltip of <paramref name="target"/> beside a finger, and closes any other it shows: above the finger,
    /// or left or right of it when there is no room above, as <see cref="HelpPlacement"/> decides. Never below it.
    /// </summary>
    /// <param name="target">The element.</param>
    /// <param name="trigger">What the user did to ask for it.</param>
    /// <param name="elapsed">How long that took, when known.</param>
    /// <param name="finger">Where the finger touches, relative to <paramref name="target"/>.</param>
    /// <param name="clearance">How far from that point the tooltip keeps.</param>
    /// <param name="swipeHint">A line to add that tells the element can be swiped, or <see langword="null"/>.</param>
    public void OpenBesideFinger(Control target, InteractionTrigger trigger, TimeSpan? elapsed, Point finger, double clearance, string? swipeHint)
    {
        this.Show(target, trigger, elapsed, swipeHint, PlacementMode.Custom, PlaceBesideFinger(finger, clearance));
    }

    /// <summary>
    /// Closes the tooltip after <paramref name="delay"/>, so that it can be read once the finger is lifted off it.
    /// </summary>
    /// <param name="delay">How long to keep it.</param>
    public void Linger(TimeSpan delay)
    {
        this.linger?.Dispose();
        this.linger = this.current == null ? null : DispatcherTimer.RunOnce(this.Close, delay);
    }

    /// <summary>
    /// Closes the tooltip if it was shown by <paramref name="trigger"/>.
    /// </summary>
    /// <param name="trigger">The trigger.</param>
    public void CloseIfOpenedBy(InteractionTrigger trigger)
    {
        if (this.current != null && this.currentTrigger == trigger)
        {
            this.Close();
        }
    }

    /// <summary>
    /// Closes the tooltip, if one is shown.
    /// </summary>
    public void Close()
    {
        if (this.current is not { } target)
        {
            return;
        }

        this.current = null;
        this.linger?.Dispose();
        this.linger = null;
        ToolTip.SetIsOpen(target, false);
        this.tipOverride?.Dispose();
        this.tipOverride = null;
        this.placementCallbackOverride?.Dispose();
        this.placementCallbackOverride = null;
        this.placementOverride?.Dispose();
        this.placementOverride = null;
        target.ClearValue(OpenedByProperty);
    }

    private static CustomPopupPlacementCallback PlaceBesideFinger(Point finger, double clearance)
    {
        // Decided when the tooltip is placed rather than when it is asked for, since only then is its size known.
        return placement =>
        {
            var target = placement.Target;
            if (TopLevel.GetTopLevel(target) is not { } topLevel || target.TranslatePoint(finger, topLevel) is not { } point)
            {
                return;
            }

            var side = HelpPlacement.Choose(
                new ContactPoint(point.X, point.Y),
                placement.PopupSize.Width,
                placement.PopupSize.Height,
                topLevel.ClientSize.Width,
                clearance);
            placement.AnchorRectangle = new Rect(point.X - clearance, point.Y - clearance, clearance * 2, clearance * 2);
            placement.Offset = default;

            // Slid along the side it is on to stay in view, but never flipped or slid across the finger. Beside the
            // finger it may be narrowed, and its text wraps.
            (placement.Anchor, placement.Gravity, placement.ConstraintAdjustment) = side switch
            {
                HelpSide.Above => (PopupAnchor.Top, PopupGravity.Top, PopupPositionerConstraintAdjustment.SlideX),
                HelpSide.Left => (PopupAnchor.Left, PopupGravity.Left, PopupPositionerConstraintAdjustment.SlideY | PopupPositionerConstraintAdjustment.ResizeX),
                _ => (PopupAnchor.Right, PopupGravity.Right, PopupPositionerConstraintAdjustment.SlideY | PopupPositionerConstraintAdjustment.ResizeX),
            };
        };
    }

    private static Control? WithHint(object? tip, string hint)
    {
        // A tip that is a control already has a place in the tree it is shown in, so it is shown as it is.
        if (tip is null or Control)
        {
            return null;
        }

        var panel = new StackPanel { Spacing = 4, Orientation = Orientation.Vertical };
        panel.Children.Add(tip is string text ? new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap } : new ContentControl { Content = tip });
        panel.Children.Add(new TextBlock { Text = hint, Opacity = 0.7, FontSize = 12, TextWrapping = TextWrapping.Wrap, Classes = { "swipe-hint" } });
        return panel;
    }

    private void Show(Control target, InteractionTrigger trigger, TimeSpan? elapsed, string? swipeHint, PlacementMode placement, CustomPopupPlacementCallback? placementCallback)
    {
        this.Close();

        // Raised first, so that a handler sees the tooltip as the application declared it, without the swipe hint.
        target.RaiseEvent(new InteractionRecognizedEventArgs(trigger, InteractionOutcome.ToolTip, elapsed));
        this.current = target;
        this.currentTrigger = trigger;

        // Overridden at animation priority rather than set, so that closing gives back whatever the application set,
        // locally, by a style or by a binding.
        this.placementOverride = target.SetValue(ToolTip.PlacementProperty, placement, BindingPriority.Animation);
        if (placementCallback != null)
        {
            this.placementCallbackOverride = target.SetValue(ToolTip.CustomPopupPlacementCallbackProperty, placementCallback, BindingPriority.Animation);
        }

        if (swipeHint != null && WithHint(ToolTip.GetTip(target), swipeHint) is { } tipWithHint)
        {
            this.tipOverride = target.SetValue(ToolTip.TipProperty, tipWithHint, BindingPriority.Animation);
        }

        target.SetValue(OpenedByProperty, trigger);
        ToolTip.SetIsOpen(target, true);
    }
}
