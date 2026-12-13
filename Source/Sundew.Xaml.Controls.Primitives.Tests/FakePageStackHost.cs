// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FakePageStackHost.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls.Primitives.Tests;

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

/// <summary>
/// A page stack control without a UI framework: a panel that lays pages out the way the Avalonia PageStackPanel does,
/// and a scroll viewer that clamps its offset against the extent it last learned of. Nothing happens on its own: tests
/// lay out, run frames and fire the settle timer when they choose, which is what makes the timing deterministic.
/// </summary>
internal sealed class FakePageStackHost : IPageStackHost
{
    /// <summary>
    /// The height of a page whose height a test has not set.
    /// </summary>
    public const double DefaultPageHeight = 400;

    /// <summary>
    /// The time between two frames.
    /// </summary>
    public static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    private readonly Dictionary<object, double> pageHeights = new();
    private IReadOnlyList<object?> items = Array.Empty<object?>();
    private double[] tops = Array.Empty<double>();
    private double[] heights = Array.Empty<double>();
    private double currentOffset;
    private double scrollViewerExtent;
    private double scrollViewerViewport;
    private bool isScrollReportPending;
    private bool[] realized = Array.Empty<bool>();

    public FakePageStackHost(double viewportHeight = 500, double padding = 24, double spacing = 24, int realizationRadius = 2)
    {
        this.ViewportHeight = viewportHeight;
        this.Padding = padding;
        this.Spacing = spacing;
        this.RealizationRadius = realizationRadius;
        this.Controller = new PageStackController(this);
    }

    public PageStackController Controller { get; }

    public double ViewportHeight { get; set; }

    public double Padding { get; }

    public double Spacing { get; }

    public double Inset => this.Padding;

    public int RealizationRadius { get; set; }

    public bool KeepPagesRealized { get; set; }

    public double CurrentOffset => this.currentOffset;

    public bool CanAnimate { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the scroll viewer reports the offsets the controller scrolls to, as a
    /// real one does: not at once, but on the next frame or layout pass, like Avalonia raises ScrollChanged after
    /// layout. It is on by default, so that every test also checks that the controller tells its own scrolling from
    /// the user's.
    /// </summary>
    public bool ReportsOwnScrolls { get; set; } = true;

    /// <summary>
    /// Gets the number of times the scroll viewer reported an offset the controller had scrolled to.
    /// </summary>
    public int OwnScrollReports { get; private set; }

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="IPageStackHost.RequestFrame"/> succeeds. A host may be
    /// unable to promise a frame even when <see cref="CanAnimate"/> said it could animate.
    /// </summary>
    public bool FramesCome { get; set; } = true;

    public int LaidOutCount => this.tops.Length;

    public IReadOnlyList<double> Tops => this.tops;

    public IReadOnlyList<double> Heights => this.heights;

    public double ExtentHeight { get; private set; }

    public IReadOnlyList<object?> Items => this.items;

    public TimeSpan Now { get; private set; } = TimeSpan.FromSeconds(10);

    public bool IsFrameRequested { get; private set; }

    public bool IsSettleTimerRunning { get; private set; }

    public int SettleTimerStarts { get; private set; }

    public List<(double Requested, double Actual)> ScrollCalls { get; } = new();

    public List<int> ActiveIndexChanges { get; } = new();

    public List<bool[]> Realizations { get; } = new();

    /// <summary>
    /// Gets the pages that have controls after the last realization.
    /// </summary>
    public int[] Realized => this.Realizations.Count == 0
        ? Array.Empty<int>()
        : Enumerable.Range(0, this.Realizations[^1].Length).Where(i => this.Realizations[^1][i]).ToArray();

    public static IReadOnlyList<object?> Pages(int count) => Enumerable.Range(0, count).Select(i => (object?)$"p{i}").ToArray();

    /// <summary>
    /// Creates a host with pages p0, p1, ... of the given heights, laid out and resting on <paramref name="activeIndex"/>.
    /// </summary>
    public static FakePageStackHost Create(double[] pageHeights, int activeIndex = 0, int realizationRadius = 2)
    {
        var host = new FakePageStackHost(realizationRadius: realizationRadius);
        var pages = Pages(pageHeights.Length);
        for (var i = 0; i < pageHeights.Length; i++)
        {
            host.SetPageHeight(pages[i]!, pageHeights[i]);
        }

        host.Controller.OnActiveIndexSet(activeIndex);
        host.Controller.ResetItems(pages);
        host.Arrange();
        return host;
    }

    public static FakePageStackHost CreateUniform(int count, int activeIndex = 0, int realizationRadius = 2) =>
        Create(Enumerable.Repeat(DefaultPageHeight, count).ToArray(), activeIndex, realizationRadius);

    public void SetPageHeight(object item, double height) => this.pageHeights[item] = height;

    /// <summary>
    /// Changes the pages the way an observable collection would, and lays them out.
    /// </summary>
    public void ChangeItems(IReadOnlyList<object?> newItems, NotifyCollectionChangedEventArgs e)
    {
        this.Controller.ChangeItems(newItems, e);
        this.Arrange();
    }

    /// <summary>
    /// Measures and arranges the panel, which tells the controller, and then lets the scroll viewer learn the new
    /// extent: in that order, as a real scroll viewer only updates its extent after its content was arranged.
    /// </summary>
    public void Arrange()
    {
        this.RecomputeLayout();
        this.Controller.OnPanelArranged();
        this.UpdateScrollViewer();
    }

    /// <summary>
    /// The user scrolls the stack's scroll viewer, by touch or by dragging the thumb, and it reports the change.
    /// </summary>
    public void UserScrollTo(double offset)
    {
        this.currentOffset = this.ClampToScrollViewer(offset);
        this.Controller.OnScrollChanged(viewportOrExtentChanged: false);
    }

    /// <summary>
    /// The scrollbar moves the offset by its own change before the scroll viewer reports it, as a click on an arrow
    /// or the track does.
    /// </summary>
    public void ScrollBarMovesTo(double offset) => this.currentOffset = this.ClampToScrollViewer(offset);

    /// <summary>
    /// The scroll viewer reports an offset change that happened earlier. One report covers every change since the
    /// last one, the controller's own included.
    /// </summary>
    public void ReportScrollChanged()
    {
        this.isScrollReportPending = false;
        this.Controller.OnScrollChanged(viewportOrExtentChanged: false);
    }

    /// <summary>
    /// The window is resized: the scroll viewer takes the new viewport at once, clamps its offset against the extent
    /// it still has from the old layout and reports the change, and only then is the panel measured and arranged
    /// for the new viewport.
    /// </summary>
    public void ResizeViewport(double height)
    {
        this.ViewportHeight = height;
        this.scrollViewerViewport = height;
        this.currentOffset = this.ClampToScrollViewer(this.currentOffset);
        this.isScrollReportPending = false;
        this.Controller.OnScrollChanged(viewportOrExtentChanged: true);
        this.Arrange();
    }

    public void RunFrame()
    {
        this.Now += FrameInterval;
        this.IsFrameRequested = false;

        // The scroll viewer reports the last frame's offset before this frame is animated.
        this.DeliverPendingScrollReport();
        this.Controller.OnFrame(this.Now);
    }

    /// <summary>
    /// Runs frames for as long as the controller asks for them.
    /// </summary>
    /// <returns>The time and offset after each frame.</returns>
    public List<(TimeSpan Time, double Offset)> RunFrames(int maxFrames = 1000)
    {
        var frames = new List<(TimeSpan Time, double Offset)>();
        while (this.IsFrameRequested)
        {
            if (frames.Count == maxFrames)
            {
                throw new InvalidOperationException("The animation does not end.");
            }

            this.RunFrame();
            frames.Add((this.Now, this.currentOffset));
        }

        return frames;
    }

    public void FireSettleTimer()
    {
        if (!this.IsSettleTimerRunning)
        {
            throw new InvalidOperationException("The settle timer is not running.");
        }

        this.IsSettleTimerRunning = false;
        this.Controller.OnSettleTimerElapsed();
    }

    double IPageStackHost.ScrollTo(double offset)
    {
        var before = this.currentOffset;
        this.currentOffset = this.ClampToScrollViewer(offset);
        this.ScrollCalls.Add((offset, this.currentOffset));

        // A scroll viewer only reports an offset that actually changed.
        if (this.ReportsOwnScrolls && this.currentOffset != before)
        {
            this.isScrollReportPending = true;
        }

        return this.currentOffset;
    }

    void IPageStackHost.SetItems(IReadOnlyList<object?> items, int[] map)
    {
        // Like the panel: pages that stay keep their controls at their new index, and pages that go lose them.
        var kept = new bool[items.Count];
        for (var i = 0; i < Math.Min(this.realized.Length, map.Length); i++)
        {
            if (this.realized[i] && map[i] >= 0 && map[i] < kept.Length)
            {
                kept[map[i]] = true;
            }
        }

        this.realized = kept;
        this.items = items;

        // The panel lays the new pages out at once, so that the controller can plan realization before the next
        // measure.
        this.RecomputeLayout();
    }

    void IPageStackHost.ApplyRealization(bool[] plan)
    {
        this.Realizations.Add((bool[])plan.Clone());
        this.realized = new bool[this.items.Count];
        Array.Copy(plan, this.realized, Math.Min(plan.Length, this.realized.Length));
    }

    bool IPageStackHost.IsRealized(int index) => index >= 0 && index < this.realized.Length && this.realized[index];

    bool IPageStackHost.RequestFrame()
    {
        this.IsFrameRequested = this.FramesCome;
        return this.FramesCome;
    }

    void IPageStackHost.StartSettleTimer()
    {
        this.IsSettleTimerRunning = true;
        this.SettleTimerStarts++;
    }

    void IPageStackHost.StopSettleTimer() => this.IsSettleTimerRunning = false;

    void IPageStackHost.OnActiveIndexChanged(int index) => this.ActiveIndexChanges.Add(index);

    /// <summary>
    /// Lays the pages out like PageStackPanel.RecomputeLayout: padding, pages with spacing between them, and room
    /// below the last page so that it, too, can snap to the top of the viewport.
    /// </summary>
    private void RecomputeLayout()
    {
        var count = this.items.Count;
        this.tops = new double[count];
        this.heights = new double[count];
        var y = this.Padding;
        for (var i = 0; i < count; i++)
        {
            this.tops[i] = y;
            this.heights[i] = this.items[i] is { } item && this.pageHeights.TryGetValue(item, out var height) ? height : DefaultPageHeight;
            y += this.heights[i] + (i < count - 1 ? this.Spacing : 0);
        }

        var contentHeight = y + this.Padding;
        var lastSnap = count > 0 ? this.tops[count - 1] - this.Padding : 0;
        this.ExtentHeight = Math.Max(contentHeight, lastSnap + this.ViewportHeight);
    }

    /// <summary>
    /// The scroll viewer learns the new extent and viewport, clamps its offset to them, and reports the change, or
    /// only an offset change it has not reported yet.
    /// </summary>
    private void UpdateScrollViewer()
    {
        if (this.scrollViewerExtent == this.ExtentHeight && this.scrollViewerViewport == this.ViewportHeight)
        {
            this.DeliverPendingScrollReport();
            return;
        }

        this.scrollViewerExtent = this.ExtentHeight;
        this.scrollViewerViewport = this.ViewportHeight;
        this.currentOffset = this.ClampToScrollViewer(this.currentOffset);
        this.isScrollReportPending = false;
        this.Controller.OnScrollChanged(viewportOrExtentChanged: true);
    }

    private void DeliverPendingScrollReport()
    {
        if (!this.isScrollReportPending)
        {
            return;
        }

        this.isScrollReportPending = false;
        this.OwnScrollReports++;
        this.Controller.OnScrollChanged(viewportOrExtentChanged: false);
    }

    private double ClampToScrollViewer(double offset) => Math.Max(0, Math.Min(offset, this.scrollViewerExtent - this.scrollViewerViewport));
}
