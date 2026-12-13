// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageStackController.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;
using System.Collections.Generic;
using System.Collections.Specialized;

/// <summary>
/// The behavior of a page stack, apart from any UI framework: a vertical stack of pages that scrolls smoothly and
/// always comes to rest on a page.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Mouse wheel notches, Page Up/Down, arrow keys and focus changes animate to the next resting position.</item>
/// <item>A touchpad swipe moves one page; inside a page taller than the viewport it scrolls freely.</item>
/// <item>Dragging the scrollbar or panning by touch scrolls freely and snaps when released.</item>
/// <item>Only pages within the realization radius of the active page, and pages in the viewport, have live controls.</item>
/// </list>
/// The page stack control of each framework owns one of these and is its <see cref="IPageStackHost"/>: it forwards
/// input and layout to it, and does what it is told.
/// </remarks>
public sealed class PageStackController
{
    /// <summary>
    /// The pause in free scrolling after which the stack comes to rest on a page.
    /// </summary>
    public static readonly TimeSpan SettleDelay = TimeSpan.FromMilliseconds(140);

    /// <summary>
    /// The distance scrolled inside an oversized page per mouse wheel notch.
    /// </summary>
    public const double WheelNotchStep = 160;

    /// <summary>
    /// The distance scrolled inside an oversized page per arrow key press.
    /// </summary>
    public const double ArrowStep = 80;

    /// <summary>
    /// The distance per notch of touchpad wheel delta.
    /// </summary>
    public const double PrecisePixelsPerNotch = 50;

    /// <summary>
    /// The share of the viewport that Page Up and Page Down move inside an oversized page.
    /// </summary>
    public const double PageStepFraction = 0.85;

    /// <summary>
    /// The accumulated touchpad delta, in notches, that turns a swipe into a page step.
    /// </summary>
    private const double PreciseStepThreshold = 0.6;

    /// <summary>
    /// A pause between touchpad wheel events, in milliseconds, that starts a new swipe.
    /// </summary>
    private const ulong WheelGestureGapMilliseconds = 180;

    private static readonly TimeSpan MinAnimationDuration = TimeSpan.FromMilliseconds(180);
    private static readonly TimeSpan MaxAnimationDuration = TimeSpan.FromMilliseconds(380);

    private readonly IPageStackHost host;

    private IReadOnlyList<object?> items = Array.Empty<object?>();
    private PageSnapGeometry? geometry;
    private PageTarget? pendingTarget;
    private bool restoreAfterItemsChange;
    private int activeIndex;

    // Animation state. The target is a page and a position inside its zone, resolved every frame.
    private PageTarget? target;
    private ScrollAnimation? animation;
    private double animationFrom;
    private bool frameRequested;
    private bool isRealizing;
    private bool isRealizationPending;

    // The last offset written by this controller, to tell its own scrolling from the user's.
    private double lastAppliedOffset;
    private double? pendingOffset;

    // Scroll anchoring: the page at the top of the viewport and the offset relative to its top.
    private int anchorIndex = -1;
    private double anchorRelative;

    // Free scrolling by the user.
    private bool isThumbDragging;
    private bool isGestureActive;
    private bool isSettlePending;
    private double? freeScrollStart;

    // Touchpad swipe tracking.
    private ulong lastWheelTimestamp;
    private int wheelDirection;
    private double wheelAccumulated;
    private bool wheelSwipeConsumed;

    /// <summary>
    /// Initializes a new instance of the <see cref="PageStackController"/> class.
    /// </summary>
    /// <param name="host">The control hosting the stack.</param>
    public PageStackController(IPageStackHost host)
    {
        this.host = host;
    }

    /// <summary>
    /// Gets the page the stack is on, or heading to.
    /// </summary>
    public int ActiveIndex => this.activeIndex;

    /// <summary>
    /// Gets the pages.
    /// </summary>
    public IReadOnlyList<object?> Items => this.items;

    /// <summary>
    /// Gets the snap geometry from the last layout, if there has been one since the pages last changed.
    /// </summary>
    public PageSnapGeometry? Geometry => this.geometry;

    /// <summary>
    /// Gets a value indicating whether a scroll animation is running.
    /// </summary>
    public bool IsScrollAnimating => this.target is not null;

    /// <summary>
    /// Gets a value indicating whether the user is scrolling freely, by dragging the thumb or panning by touch.
    /// </summary>
    public bool IsFreeScrolling => this.isThumbDragging || this.isGestureActive;

    private bool HasGeometry => this.geometry is { Count: > 0 };

    /// <summary>
    /// Tells whether a touchpad sent a wheel delta: touchpads send small fractional deltas, mouse wheels whole notches.
    /// </summary>
    /// <param name="notches">The delta in notches.</param>
    /// <returns><c>true</c> if the delta is fractional.</returns>
    public static bool IsPreciseDelta(double notches)
    {
        var magnitude = Math.Abs(notches);
        return magnitude < 0.99 || Math.Abs(magnitude - Math.Round(magnitude)) > 0.01;
    }

    /// <summary>
    /// Tells what a scroll viewer inside a page makes of the wheel.
    /// </summary>
    /// <param name="offset">The scroll viewer's vertical offset.</param>
    /// <param name="extent">The height of its content.</param>
    /// <param name="viewport">The height of its viewport.</param>
    /// <param name="notches">The wheel delta; positive scrolls up.</param>
    /// <param name="chains">Whether a wheel it cannot use goes on to the stack.</param>
    /// <returns>What it does with the wheel.</returns>
    public static NestedScroll EvaluateNestedScroller(double offset, double extent, double viewport, double notches, bool chains)
    {
        var max = extent - viewport;
        if (max <= PageSnapGeometry.Epsilon)
        {
            // Its content fits: nothing to scroll.
            return NestedScroll.None;
        }

        var canScroll = notches > 0 ? offset > PageSnapGeometry.Epsilon : offset < max - PageSnapGeometry.Epsilon;
        if (canScroll)
        {
            return NestedScroll.CanScroll;
        }

        return chains ? NestedScroll.None : NestedScroll.AtLimit;
    }

    /// <summary>
    /// Replaces the pages with a different items source, or the first one, and starts over on the same page number.
    /// </summary>
    /// <param name="newItems">The pages.</param>
    public void ResetItems(IReadOnlyList<object?> newItems)
    {
        this.StopAnimation();
        var map = ItemRemapper.Map(this.items, newItems);
        this.items = newItems;
        this.geometry = null;
        this.anchorIndex = -1;
        this.pendingOffset = null;
        this.restoreAfterItemsChange = false;
        this.host.SetItems(this.items, map);

        if (this.items.Count > 0)
        {
            var index = PageMath.Clamp(this.activeIndex, 0, this.items.Count - 1);
            this.pendingTarget = new PageTarget(index, 0);
            this.SetActiveIndex(index);
        }

        this.UpdateRealization();
    }

    /// <summary>
    /// Pages were added, removed, moved or replaced: keeps showing the same content, carries on with a running
    /// animation, and keeps the controls of pages that are still there.
    /// </summary>
    /// <param name="newItems">The pages after the change.</param>
    /// <param name="e">The change.</param>
    public void ChangeItems(IReadOnlyList<object?> newItems, NotifyCollectionChangedEventArgs e)
    {
        if ((this.geometry is null && !this.restoreAfterItemsChange) || this.items.Count == 0 || newItems.Count == 0)
        {
            // Never laid out, or starting from or ending with no pages: nothing to keep.
            this.ResetItems(newItems);
            return;
        }

        // Several changes before the next layout chain up: each maps from the pages as the previous one left them.
        var map = ItemRemapper.FromChange(e, this.items.Count, newItems.Count) ?? ItemRemapper.Map(this.items, newItems);
        var count = newItems.Count;

        var anchor = this.anchorIndex >= 0 ? this.anchorIndex : this.activeIndex;
        var anchorKept = anchor < map.Length && map[anchor] >= 0;
        var relative = anchorKept && this.anchorIndex >= 0 ? this.anchorRelative : -this.host.Inset;

        PageTarget? newTarget = null;
        if (this.target is { } running)
        {
            newTarget = running.Index < map.Length && map[running.Index] >= 0
                ? running with { Index = map[running.Index] }
                : new PageTarget(ItemRemapper.Follow(map, running.Index, count), 0);
        }

        var active = ItemRemapper.Follow(map, this.activeIndex, count);

        this.items = newItems;
        this.geometry = null;
        this.host.SetItems(newItems, map);
        this.anchorIndex = ItemRemapper.Follow(map, anchor, count);
        this.anchorRelative = relative;
        this.target = newTarget;
        this.animation = null;
        this.pendingOffset = null;
        this.restoreAfterItemsChange = true;
        this.SetActiveIndex(newTarget?.Index ?? active);
        this.UpdateRealization();
    }

    /// <summary>
    /// Realizes and unrealizes pages for the active page and the viewport. When the host keeps realized pages, only
    /// realizes. A call made while pages are being realized, from a handler of the host's realization events say, is
    /// run once the current one is done, so that the latest plan wins.
    /// </summary>
    public void UpdateRealization()
    {
        if (this.isRealizing)
        {
            this.isRealizationPending = true;
            return;
        }

        this.isRealizing = true;
        try
        {
            do
            {
                this.isRealizationPending = false;
                this.ApplyRealizationPlan();
            }
            while (this.isRealizationPending);
        }
        finally
        {
            this.isRealizing = false;
        }
    }

    /// <summary>
    /// Scrolls to the start of a page.
    /// </summary>
    /// <param name="index">The page.</param>
    /// <param name="animate">Whether to animate.</param>
    public void ScrollToPage(int index, bool animate = true) => this.ScrollTo(new PageTarget(index, 0), animate);

    /// <summary>
    /// Scrolls to the end of the last page, which may be taller than the viewport.
    /// </summary>
    public void ScrollToEnd() => this.ScrollTo(new PageTarget(this.items.Count - 1, double.MaxValue), animate: true);

    /// <summary>
    /// Moves one step toward the end: through an oversized page, or to the next page.
    /// </summary>
    /// <returns><c>true</c> if it moved.</returns>
    public bool ScrollDown() => this.Step(+1, this.host.ViewportHeight * PageStepFraction);

    /// <summary>
    /// Moves one step toward the start: through an oversized page, or to the previous page.
    /// </summary>
    /// <returns><c>true</c> if it moved.</returns>
    public bool ScrollUp() => this.Step(-1, this.host.ViewportHeight * PageStepFraction);

    /// <summary>
    /// Handles a navigation key the host has decided is the stack's to handle.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns><c>true</c> if the stack has pages and so handled the key.</returns>
    public bool OnKey(PageStackKey key)
    {
        if (!this.HasGeometry)
        {
            return false;
        }

        switch (key)
        {
            case PageStackKey.PageDown:
                this.Step(+1, this.host.ViewportHeight * PageStepFraction);
                break;
            case PageStackKey.PageUp:
                this.Step(-1, this.host.ViewportHeight * PageStepFraction);
                break;
            case PageStackKey.Down:
                this.Step(+1, ArrowStep);
                break;
            case PageStackKey.Up:
                this.Step(-1, ArrowStep);
                break;
            case PageStackKey.Home:
                this.ScrollToPage(0);
                break;
            case PageStackKey.End:
                this.ScrollToEnd();
                break;
            default:
                return false;
        }

        return true;
    }

    /// <summary>
    /// Handles the mouse wheel or a touchpad over the stack.
    /// </summary>
    /// <param name="notches">The vertical delta in notches; positive scrolls up.</param>
    /// <param name="timestampMilliseconds">When the event happened, to group touchpad events into swipes.</param>
    /// <param name="nested">What a scroll viewer inside a page under the pointer makes of the wheel.</param>
    /// <returns>What the stack did.</returns>
    public WheelResult OnWheel(double notches, ulong timestampMilliseconds, NestedScroll nested)
    {
        if (!this.HasGeometry || Math.Abs(notches) < double.Epsilon)
        {
            return WheelResult.NotHandled;
        }

        var direction = notches < 0 ? +1 : -1;
        var precise = IsPreciseDelta(notches);
        if (precise)
        {
            this.TrackSwipe(direction, timestampMilliseconds);
        }

        switch (nested)
        {
            case NestedScroll.CanScroll:
                // A scrollable area inside the page goes first. A touchpad swipe that scrolled it does not also turn
                // the page when it reaches the end: that takes a new swipe.
                if (precise)
                {
                    this.wheelSwipeConsumed = true;
                }

                return WheelResult.NotHandled;

            case NestedScroll.AtLimit:
                // At the end of an area that does not chain: nothing moves, neither the area nor the stack.
                if (precise)
                {
                    this.wheelSwipeConsumed = true;
                }

                return WheelResult.BlockedAtNestedLimit;
        }

        if (precise)
        {
            this.OnPreciseWheel(notches, direction);
            return WheelResult.Handled;
        }

        var count = Math.Max(1, (int)Math.Round(Math.Abs(notches)));
        for (var i = 0; i < count; i++)
        {
            this.Step(direction, WheelNotchStep);
        }

        return WheelResult.Handled;
    }

    /// <summary>
    /// Handles a click on a scrollbar arrow or its track, which steps through pages like the keyboard does. The
    /// scrollbar may already have moved the offset by its own change, and reported it, by then: either way the view is
    /// put back where the stack had it and stepped from there.
    /// </summary>
    /// <param name="direction">+1 toward the end, -1 toward the start.</param>
    /// <param name="large">Whether the track was clicked, rather than an arrow.</param>
    public void OnScrollBarStep(int direction, bool large)
    {
        if (!this.HasGeometry || direction == 0)
        {
            return;
        }

        var step = large ? this.host.ViewportHeight * PageStepFraction : ArrowStep;

        // When the scrollbar's own change was reported first, it counted as free scrolling from where the stack was.
        var back = this.freeScrollStart ?? this.lastAppliedOffset;
        this.StopSettle();
        this.freeScrollStart = null;
        var from = this.target is { } running ? this.Resolve(running) : back;
        this.ApplyOffset(back);
        this.Step(Math.Sign(direction), step, from);
    }

    /// <summary>
    /// Brings part of a page into view, scrolling as little as possible but never leaving the page's snap zone.
    /// </summary>
    /// <param name="index">The page.</param>
    /// <param name="top">The top of what to show, in panel coordinates.</param>
    /// <param name="bottom">The bottom of what to show, in panel coordinates.</param>
    /// <returns><c>true</c> if the request was the stack's, whether or not it had to scroll.</returns>
    public bool BringIntoView(int index, double top, double bottom)
    {
        if (!this.HasGeometry || index < 0 || index >= this.geometry!.Count)
        {
            return false;
        }

        var offset = this.target is { } current ? this.Resolve(current) : this.host.CurrentOffset;
        var viewport = this.host.ViewportHeight;
        var inset = this.host.Inset;
        var desired = offset;
        if (top < offset + inset)
        {
            desired = top - inset;
        }
        else if (bottom > offset + viewport - inset)
        {
            desired = bottom + inset - viewport;
        }

        var start = this.geometry.StartOf(index);
        desired = PageMath.Clamp(desired, start, this.geometry.EndOf(index));
        if (Math.Abs(desired - offset) > PageSnapGeometry.Epsilon)
        {
            this.AnimateTo(new PageTarget(index, desired - start));
        }

        return true;
    }

    /// <summary>
    /// The user started dragging the stack's scrollbar thumb.
    /// </summary>
    public void OnThumbDragStarted()
    {
        this.isThumbDragging = true;
        this.StopSettle();
        this.pendingOffset = null;
        this.StopAnimation();
    }

    /// <summary>
    /// The user let go of the stack's scrollbar thumb.
    /// </summary>
    public void OnThumbDragCompleted()
    {
        this.isThumbDragging = false;
        this.Settle(towardMovement: false);
    }

    /// <summary>
    /// The user started panning the stack by touch.
    /// </summary>
    public void OnGestureStarted()
    {
        this.isGestureActive = true;
        this.StopSettle();
        this.pendingOffset = null;
        this.StopAnimation();
    }

    /// <summary>
    /// The user stopped panning the stack, inertia included.
    /// </summary>
    public void OnGestureEnded()
    {
        this.isGestureActive = false;
        this.Settle(towardMovement: false);
    }

    /// <summary>
    /// The settle timer elapsed: free scrolling has paused.
    /// </summary>
    public void OnSettleTimerElapsed() => this.Settle(towardMovement: true);

    /// <summary>
    /// Brings the stack to rest on the nearest page, when it was shown again after being left between pages, say.
    /// </summary>
    public void SettleNow() => this.Settle(towardMovement: false);

    /// <summary>
    /// The control was taken out of view: no frames come while it is, so a running animation finishes at its target
    /// instead of stopping halfway.
    /// </summary>
    public void OnDetached()
    {
        this.StopSettle();
        this.frameRequested = false;
        if (this.target is { } running && this.HasGeometry)
        {
            this.ApplyOffset(this.Resolve(running));
            this.FinishAnimation();
        }
        else
        {
            this.StopAnimation();
        }
    }

    /// <summary>
    /// The active page was set from outside: scrolls there.
    /// </summary>
    /// <param name="index">The page.</param>
    /// <param name="animate">Whether to animate.</param>
    public void OnActiveIndexSet(int index, bool animate = true)
    {
        if (this.items.Count == 0)
        {
            // Nothing to scroll yet: remember the page for when there are pages.
            this.activeIndex = index;
            return;
        }

        this.ScrollToPage(index, animate);
    }

    /// <summary>
    /// A frame is about to be drawn: advances a running animation.
    /// </summary>
    /// <param name="now">The time of the frame, from a clock that only moves forward.</param>
    public void OnFrame(TimeSpan now)
    {
        this.frameRequested = false;
        if (this.target is not { } running || !this.HasGeometry)
        {
            return;
        }

        var to = this.Resolve(running);
        this.animation ??= ScrollAnimation.Create(this.animationFrom, to, now, this.host.ViewportHeight, MinAnimationDuration, MaxAnimationDuration);

        // A scroll that came in during the animation is overruled by it, so where that scroll started is moot.
        this.freeScrollStart = null;
        if (this.animation.IsCompleteAt(now))
        {
            this.ApplyOffset(to);
            this.FinishAnimation();
            return;
        }

        this.ApplyOffset(this.animation.ValueAt(now, to));
        this.ContinueAnimation(running);
    }

    /// <summary>
    /// The panel was arranged: refreshes the geometry and keeps the view anchored.
    /// </summary>
    public void OnPanelArranged()
    {
        var previous = this.geometry;
        var current = this.BuildGeometry();
        this.geometry = current;
        if (current.Count == 0)
        {
            return;
        }

        if (this.pendingTarget is { } pending)
        {
            this.pendingTarget = null;
            this.restoreAfterItemsChange = false;
            this.JumpTo(pending with { Index = PageMath.Clamp(pending.Index, 0, current.Count - 1) });
            return;
        }

        if (this.restoreAfterItemsChange)
        {
            this.restoreAfterItemsChange = false;
            this.RestoreAfterItemsChange(current);
            return;
        }

        if (previous is null || previous.Count != current.Count || !previous.LayoutDiffers(current))
        {
            return;
        }

        // Pages above the viewport changed height, realized for the first time or reflowed by a resize: keep the
        // page at the top of the viewport where it was.
        if (!this.isThumbDragging && this.anchorIndex >= 0 && this.anchorIndex < current.Count)
        {
            var delta = current.TopOf(this.anchorIndex) - previous.TopOf(this.anchorIndex);
            if (Math.Abs(delta) > PageSnapGeometry.Epsilon)
            {
                if (this.animation is not null)
                {
                    this.animation = this.animation.Shift(delta);
                }
                else
                {
                    this.animationFrom += delta;
                }

                this.ApplyOffset(current.TopOf(this.anchorIndex) + this.anchorRelative);
            }
        }

        // When idle, a layout change must not leave the stack between pages. The offset this controller asked for
        // counts, not one the scroll viewer clamped against an extent it has not updated yet.
        if (!this.IsScrollAnimating && !this.IsFreeScrolling && !this.isSettlePending)
        {
            var offset = this.pendingOffset ?? this.host.CurrentOffset;
            var nearest = current.Nearest(offset);
            if (Math.Abs(nearest - offset) > PageSnapGeometry.Epsilon)
            {
                this.ApplyOffset(nearest);
            }
        }
    }

    /// <summary>
    /// The scroll viewer's offset, viewport or extent changed. The host must call this when the viewport or the extent
    /// changes even if the offset does not, and on a platform whose scroll viewer raises no event for that too: an
    /// offset the scroll viewer could not take yet, because its extent had not caught up, is applied again from here.
    /// </summary>
    /// <param name="viewportOrExtentChanged">Whether the viewport or the extent changed, rather than only the offset.</param>
    public void OnScrollChanged(bool viewportOrExtentChanged)
    {
        if (this.pendingOffset is { } pending)
        {
            this.ApplyOffset(pending);
        }

        var offset = this.host.CurrentOffset;
        var ours = Math.Abs(offset - this.lastAppliedOffset) <= PageSnapGeometry.Epsilon;
        if (!ours
            && viewportOrExtentChanged
            && !this.IsFreeScrolling
            && this.geometry is { Count: > 0 } laidOut
            && this.anchorIndex >= 0 && this.anchorIndex < laidOut.Count)
        {
            // The scroll viewer applies a new viewport before the new extent, clamping the offset in between, a
            // taller window on the last pages say. Not the user's doing: put the anchored page back.
            this.ApplyOffset(laidOut.TopOf(this.anchorIndex) + this.anchorRelative);
            offset = this.host.CurrentOffset;
            ours = Math.Abs(offset - this.lastAppliedOffset) <= PageSnapGeometry.Epsilon;
        }

        if (!ours)
        {
            // The user scrolled (scrollbar, touch, a nested scroller chaining) or the viewer clamped the offset.
            this.freeScrollStart ??= this.lastAppliedOffset;
            this.lastAppliedOffset = offset;
            if (this.IsFreeScrolling)
            {
                this.StopAnimation();
            }

            this.UpdateAnchor(offset);
            if (!this.IsScrollAnimating && this.HasGeometry)
            {
                this.SetActiveIndex(this.geometry!.ActiveIndexAt(offset));
            }

            if (!this.IsScrollAnimating)
            {
                this.isSettlePending = true;
                this.host.StopSettleTimer();
                this.host.StartSettleTimer();
            }
        }

        this.UpdateRealization();
    }

    private PageSnapGeometry BuildGeometry()
    {
        var viewport = this.host.ViewportHeight;
        var maxOffset = Math.Max(0, this.host.ExtentHeight - viewport);
        return new PageSnapGeometry(this.host.Tops, this.host.Heights, viewport, maxOffset, this.host.Inset);
    }

    /// <summary>
    /// After an items change: puts the page that was at the top back there, then goes on as before.
    /// </summary>
    private void RestoreAfterItemsChange(PageSnapGeometry current)
    {
        if (this.anchorIndex >= 0 && this.anchorIndex < current.Count)
        {
            this.ApplyOffset(current.TopOf(this.anchorIndex) + this.anchorRelative);
        }

        if (this.target is { } running)
        {
            this.AnimateTo(running);
            return;
        }

        if (this.IsFreeScrolling || this.isSettlePending)
        {
            return;
        }

        var offset = this.pendingOffset ?? this.host.CurrentOffset;
        this.JumpTo(this.TargetFromOffset(current.Nearest(offset)));
    }

    private void SetActiveIndex(int index)
    {
        if (this.activeIndex == index)
        {
            return;
        }

        this.activeIndex = index;
        this.host.OnActiveIndexChanged(index);
    }

    private void ApplyOffset(double value)
    {
        if (this.HasGeometry)
        {
            value = PageMath.Clamp(value, 0, this.geometry!.MaxOffset);
        }

        var actual = this.host.ScrollTo(value);
        this.lastAppliedOffset = actual;

        // The scroll viewer clamps against its current extent, which may lag behind a layout change. Remember what was
        // asked for; OnScrollChanged applies it once the extent has caught up.
        this.pendingOffset = Math.Abs(actual - value) > PageSnapGeometry.Epsilon ? value : null;
        this.UpdateAnchor(value);
    }

    private void UpdateAnchor(double offset)
    {
        if (!this.HasGeometry)
        {
            // Mid-rebuild: keep the anchor for the next layout.
            return;
        }

        var zone = this.geometry!.ZoneAt(offset);
        this.anchorIndex = zone >= 0 ? zone : this.geometry.ActiveIndexAt(offset);
        this.anchorRelative = offset - this.geometry.TopOf(this.anchorIndex);
    }

    private PageTarget TargetFromOffset(double offset)
    {
        var laidOut = this.geometry!;
        var zone = laidOut.ZoneAt(offset);
        var index = zone >= 0 ? zone : laidOut.ActiveIndexAt(offset);
        return new PageTarget(index, offset - laidOut.StartOf(index));
    }

    private double Resolve(PageTarget page)
    {
        var laidOut = this.geometry!;
        var index = PageMath.Clamp(page.Index, 0, laidOut.Count - 1);
        var start = laidOut.StartOf(index);
        var relative = page.Relative >= double.MaxValue / 2 ? laidOut.EndOf(index) - start : page.Relative;
        return PageMath.Clamp(start + relative, start, laidOut.EndOf(index));
    }

    private bool Step(int direction, double step, double? from = null)
    {
        if (!this.HasGeometry)
        {
            return false;
        }

        var start = from ?? (this.target is { } running ? this.Resolve(running) : this.host.CurrentOffset);
        var to = direction > 0 ? this.geometry!.Next(start, step) : this.geometry!.Previous(start, step);
        if (Math.Abs(to - start) <= PageSnapGeometry.Epsilon)
        {
            return false;
        }

        this.AnimateTo(this.TargetFromOffset(to));
        return true;
    }

    private void ScrollTo(PageTarget page, bool animate)
    {
        if (this.items.Count == 0)
        {
            return;
        }

        page = page with { Index = PageMath.Clamp(page.Index, 0, this.items.Count - 1) };
        if (this.geometry is null || this.geometry.Count != this.items.Count)
        {
            this.pendingTarget = page;
            this.SetActiveIndex(page.Index);
            this.UpdateRealization();
            return;
        }

        if (!animate || !this.host.CanAnimate)
        {
            this.JumpTo(page);
            return;
        }

        var current = this.host.CurrentOffset;
        var currentIndex = this.geometry.ActiveIndexAt(current);

        // Subtract rather than add one to the radius, which may be as large as int.MaxValue.
        if (Math.Abs(page.Index - currentIndex) - 1 > this.host.RealizationRadius)
        {
            // Jump to just before the target, so that the animation is short and only crosses pages that are realized
            // around the new active page.
            this.StopAnimation();
            this.SetActiveIndex(page.Index);
            var destination = this.Resolve(page);
            var lead = Math.Min(this.host.ViewportHeight * 0.6, Math.Abs(destination - current));
            this.ApplyOffset(page.Index > currentIndex ? destination - lead : destination + lead);
            this.UpdateRealization();
        }

        this.AnimateTo(page);
    }

    private void JumpTo(PageTarget page)
    {
        // The stack takes the offset over: a free scroll before this is done with.
        this.freeScrollStart = null;
        this.StopAnimation();
        this.SetActiveIndex(page.Index);
        if (this.HasGeometry)
        {
            this.ApplyOffset(this.Resolve(page));
        }

        this.UpdateRealization();
    }

    private void AnimateTo(PageTarget page)
    {
        this.StopSettle();
        this.freeScrollStart = null;
        if (!this.host.CanAnimate)
        {
            this.JumpTo(page);
            return;
        }

        this.target = page;
        this.animation = null;
        this.animationFrom = this.host.CurrentOffset;
        this.SetActiveIndex(page.Index);
        this.UpdateRealization();
        this.ContinueAnimation(page);
    }

    /// <summary>
    /// Asks for the next frame of an animation to <paramref name="page"/>; a host that cannot promise one gets the
    /// end of it at once, rather than an animation that never runs and never ends.
    /// </summary>
    private void ContinueAnimation(PageTarget page)
    {
        this.RequestFrame();
        if (!this.frameRequested && this.HasGeometry)
        {
            this.ApplyOffset(this.Resolve(page));
            this.FinishAnimation();
        }
    }

    private void RequestFrame()
    {
        if (this.frameRequested)
        {
            return;
        }

        this.frameRequested = this.host.RequestFrame();
    }

    private void FinishAnimation()
    {
        this.target = null;
        this.animation = null;
        if (this.HasGeometry)
        {
            this.SetActiveIndex(this.geometry!.ActiveIndexAt(this.host.CurrentOffset));
        }

        this.UpdateRealization();
    }

    private void StopAnimation()
    {
        this.target = null;
        this.animation = null;
    }

    private void StopSettle()
    {
        this.isSettlePending = false;
        this.host.StopSettleTimer();
    }

    /// <summary>
    /// Brings free scrolling to rest. After a scrollbar drag, a touch pan or a long scroll the nearest page wins;
    /// after a small scroll of some other kind, a nested list scrolling on at its end or Ctrl+wheel say, the stack
    /// moves on in that direction, so that it does not spring back.
    /// </summary>
    private void Settle(bool towardMovement)
    {
        this.StopSettle();
        var start = this.freeScrollStart;
        this.freeScrollStart = null;
        if (!this.HasGeometry || this.IsScrollAnimating || this.IsFreeScrolling)
        {
            return;
        }

        var laidOut = this.geometry!;
        var offset = this.host.CurrentOffset;
        var nearest = laidOut.Nearest(offset);
        if (Math.Abs(nearest - offset) > PageSnapGeometry.Epsilon
            && towardMovement
            && start is { } from
            && Math.Abs(offset - from) < this.host.ViewportHeight / 2)
        {
            var directed = nearest;
            if (offset > from + PageSnapGeometry.Epsilon)
            {
                directed = laidOut.Next(offset, WheelNotchStep);
            }
            else if (offset < from - PageSnapGeometry.Epsilon)
            {
                directed = laidOut.Previous(offset, WheelNotchStep);
            }

            // Past the last page, in a larger bottom padding, there is nothing further: take the nearest page.
            if (laidOut.ZoneAt(directed) >= 0 && Math.Abs(directed - offset) > PageSnapGeometry.Epsilon)
            {
                nearest = directed;
            }
        }

        if (Math.Abs(nearest - offset) > PageSnapGeometry.Epsilon)
        {
            this.AnimateTo(this.TargetFromOffset(nearest));
        }
        else
        {
            this.SetActiveIndex(laidOut.ActiveIndexAt(offset));
            this.UpdateRealization();
        }
    }

    /// <summary>
    /// Touchpad events with no pause between them, in one direction, belong to one swipe.
    /// </summary>
    private void TrackSwipe(int direction, ulong timestamp)
    {
        var newSwipe = timestamp - this.lastWheelTimestamp > WheelGestureGapMilliseconds || direction != this.wheelDirection;
        this.lastWheelTimestamp = timestamp;
        if (newSwipe)
        {
            this.wheelDirection = direction;
            this.wheelAccumulated = 0;
            this.wheelSwipeConsumed = false;
        }
    }

    private void OnPreciseWheel(double notches, int direction)
    {
        if (this.wheelSwipeConsumed)
        {
            // One page per swipe, including the inertia the touchpad driver adds after the fingers lift.
            return;
        }

        var laidOut = this.geometry!;
        var offset = this.target is { } running ? this.Resolve(running) : this.host.CurrentOffset;
        var zone = laidOut.ZoneAt(offset);
        if (zone >= 0 && laidOut.IsOversized(zone))
        {
            var next = PageMath.Clamp(offset - (notches * PrecisePixelsPerNotch), laidOut.StartOf(zone), laidOut.EndOf(zone));
            if (Math.Abs(next - offset) > 0.01)
            {
                // Touchpad deltas are already smooth: follow the fingers inside a tall page. While an animation is
                // still gliding there, move its target instead, so that the view does not jump.
                if (this.target is not null)
                {
                    this.target = new PageTarget(zone, next - laidOut.StartOf(zone));
                    this.SetActiveIndex(zone);
                }
                else
                {
                    this.ApplyOffset(next);
                }

                this.wheelAccumulated = 0;
                return;
            }
        }

        this.wheelAccumulated += Math.Abs(notches);
        if (this.wheelAccumulated >= PreciseStepThreshold)
        {
            this.wheelSwipeConsumed = true;
            this.Step(direction, WheelNotchStep);
        }
    }

    private void ApplyRealizationPlan()
    {
        if (this.items.Count == 0 || this.host.LaidOutCount != this.items.Count)
        {
            return;
        }

        bool[]? keep = null;
        if (this.host.KeepPagesRealized)
        {
            keep = new bool[this.items.Count];
            for (var i = 0; i < keep.Length; i++)
            {
                keep[i] = this.host.IsRealized(i);
            }
        }

        var plan = PageRealizationPlanner.Plan(
            this.host.Tops,
            this.host.Heights,
            this.activeIndex,
            this.host.RealizationRadius,
            this.host.CurrentOffset,
            this.host.ViewportHeight,
            keep);
        this.host.ApplyRealization(plan);
    }

    /// <summary>
    /// A resting position: a page and an offset relative to the start of its snap zone.
    /// </summary>
    private readonly record struct PageTarget(int Index, double Relative);
}
