// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageStack.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

/// <summary>
/// A snapping page stack: a vertical stack of pages that scrolls smoothly and always comes to rest on a page.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Mouse wheel notches, Page Up/Down, arrow keys and focus changes animate to the next resting position.</item>
/// <item>A touchpad swipe moves one page; inside a page taller than the viewport it scrolls freely.</item>
/// <item>Dragging the scrollbar or panning by touch scrolls freely and snaps when released.</item>
/// <item>Only pages within <see cref="RealizationRadius"/> of the active page, and pages in the viewport, have live controls;
/// with <see cref="KeepPagesRealized"/> on, pages keep their controls once they have them.</item>
/// <item>A scroll viewer inside a page gets the wheel first; at its end it passes the wheel on to the stack, or, when
/// <see cref="IsNestedScrollChainingEnabled"/> is off, keeps it and shows <see cref="ScrollLimitFeedback"/>.</item>
/// <item>Any other control inside a page that uses the wheel itself, a data grid or a focused numeric up-down say, keeps
/// the wheel while it uses it: the stack only moves on a wheel that nothing inside the page has handled.</item>
/// <item>The wheel over a popup opened from a page, a combo box drop-down say, never moves the stack.</item>
/// </list>
/// </remarks>
public class PageStack : Control, IPageStackHost
{
    /// <summary>
    /// Identifies the <see cref="ItemsSource"/> property.
    /// </summary>
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<PageStack, IEnumerable?>(nameof(ItemsSource));

    /// <summary>
    /// Identifies the <see cref="ItemTemplate"/> property.
    /// </summary>
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<PageStack, IDataTemplate?>(nameof(ItemTemplate));

    /// <summary>
    /// Identifies the <see cref="ActiveIndex"/> property.
    /// </summary>
    public static readonly StyledProperty<int> ActiveIndexProperty =
        AvaloniaProperty.Register<PageStack, int>(nameof(ActiveIndex), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// Identifies the <see cref="RealizationRadius"/> property.
    /// </summary>
    public static readonly StyledProperty<int> RealizationRadiusProperty =
        AvaloniaProperty.Register<PageStack, int>(nameof(RealizationRadius), 2, validate: value => value >= 0);

    /// <summary>
    /// Identifies the <see cref="KeepPagesRealized"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> KeepPagesRealizedProperty =
        AvaloniaProperty.Register<PageStack, bool>(nameof(KeepPagesRealized));

    /// <summary>
    /// Identifies the <see cref="Spacing"/> property.
    /// </summary>
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<PageStack, double>(nameof(Spacing), 24);

    /// <summary>
    /// Identifies the <see cref="Padding"/> property.
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        AvaloniaProperty.Register<PageStack, Thickness>(nameof(Padding), new Thickness(24));

    /// <summary>
    /// Identifies the <see cref="MaxPageWidth"/> property.
    /// </summary>
    public static readonly StyledProperty<double> MaxPageWidthProperty =
        AvaloniaProperty.Register<PageStack, double>(nameof(MaxPageWidth), 960);

    /// <summary>
    /// Identifies the <see cref="FillViewport"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> FillViewportProperty =
        AvaloniaProperty.Register<PageStack, bool>(nameof(FillViewport));

    /// <summary>
    /// Identifies the <see cref="IsNestedScrollChainingEnabled"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> IsNestedScrollChainingEnabledProperty =
        AvaloniaProperty.Register<PageStack, bool>(nameof(IsNestedScrollChainingEnabled), true);

    /// <summary>
    /// Identifies the <see cref="ScrollLimitFeedback"/> property.
    /// </summary>
    public static readonly StyledProperty<ScrollLimitFeedback> ScrollLimitFeedbackProperty =
        AvaloniaProperty.Register<PageStack, ScrollLimitFeedback>(nameof(ScrollLimitFeedback), global::Sundew.Xaml.Controls.ScrollLimitFeedback.Scrollbar);

    /// <summary>
    /// Identifies the <see cref="ScrollLimitColor"/> property.
    /// </summary>
    public static readonly StyledProperty<Color?> ScrollLimitColorProperty =
        AvaloniaProperty.Register<PageStack, Color?>(nameof(ScrollLimitColor));

    /// <summary>
    /// Identifies the <see cref="IsAnimationEnabled"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> IsAnimationEnabledProperty =
        AvaloniaProperty.Register<PageStack, bool>(nameof(IsAnimationEnabled), true);

    private readonly ScrollViewer scrollViewer;
    private readonly PageStackPanel panel;
    private readonly ScrollLimitIndicator scrollLimitIndicator;
    private readonly DispatcherTimer settleTimer;
    private readonly PageStackController controller;
    private ScrollBar? verticalScrollBar;
    private INotifyCollectionChanged? observedCollection;
    private bool updatingActiveIndex;

    // The wheel event over a page that the stack's tunnel handler left for the controls inside the page to take first.
    private PointerWheelEventArgs? deferredWheel;

    // The height the stack was measured with: the viewport height for this layout pass, before the scroll viewer knows it.
    private double measureHeight = double.NaN;

    /// <summary>
    /// Initializes a new instance of the <see cref="PageStack"/> class.
    /// </summary>
    public PageStack()
    {
        this.controller = new PageStackController(this);
        this.panel = new PageStackPanel(this);
        this.scrollViewer = new ScrollViewer
        {
            Content = this.panel,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalSnapPointsType = SnapPointsType.None,
            IsScrollChainingEnabled = false,
        };
        this.scrollLimitIndicator = new ScrollLimitIndicator();

        this.LogicalChildren.Add(this.scrollViewer);
        this.VisualChildren.Add(this.scrollViewer);
        this.VisualChildren.Add(this.scrollLimitIndicator);

        this.scrollViewer.ScrollChanged += this.OnScrollChanged;
        this.scrollViewer.AddHandler(PointerWheelChangedEvent, this.OnPointerWheelChanged, RoutingStrategies.Tunnel);

        // The panel is inside the stack's scroll viewer, so this runs after the controls in the page and before the
        // scroll viewer's own wheel handling.
        this.panel.AddHandler(PointerWheelChangedEvent, this.OnPanelPointerWheelChanged, RoutingStrategies.Bubble, handledEventsToo: true);
        this.scrollViewer.AddHandler(Thumb.DragStartedEvent, this.OnThumbDragStarted, RoutingStrategies.Bubble, handledEventsToo: true);
        this.scrollViewer.AddHandler(Thumb.DragCompletedEvent, this.OnThumbDragCompleted, RoutingStrategies.Bubble, handledEventsToo: true);
        this.scrollViewer.TemplateApplied += this.OnScrollViewerTemplateApplied;
        this.scrollViewer.AddHandler(ScrollGestureEvent, this.OnScrollGesture, RoutingStrategies.Bubble, handledEventsToo: true);
        this.scrollViewer.AddHandler(ScrollGestureEndedEvent, this.OnScrollGestureEnded, RoutingStrategies.Bubble, handledEventsToo: true);
        this.panel.AddHandler(RequestBringIntoViewEvent, this.OnRequestBringIntoView, RoutingStrategies.Bubble, handledEventsToo: true);
        this.AddHandler(KeyDownEvent, this.OnKeyDownTunnel, RoutingStrategies.Tunnel);
        this.AddHandler(PointerPressedEvent, this.OnPointerPressedTunnel, RoutingStrategies.Tunnel, handledEventsToo: true);

        this.settleTimer = new DispatcherTimer { Interval = PageStackController.SettleDelay };
        this.settleTimer.Tick += this.OnSettleTimerTick;

        this.Focusable = true;
        this.ClipToBounds = true;
    }

    /// <summary>
    /// Raised when a page gets a live control.
    /// </summary>
    public event EventHandler<PageStackPageEventArgs>? PageRealized;

    /// <summary>
    /// Raised when a page's control is discarded.
    /// </summary>
    public event EventHandler<PageStackPageEventArgs>? PageUnrealized;

    /// <summary>
    /// Raised when the wheel pushes against the end of a scroll viewer inside a page that does not pass it on.
    /// </summary>
    public event EventHandler<ScrollLimitReachedEventArgs>? ScrollLimitReached;

    /// <summary>
    /// Gets or sets the pages. Each item is shown through <see cref="ItemTemplate"/> or a matching data template.
    /// </summary>
    public IEnumerable? ItemsSource
    {
        get => this.GetValue(ItemsSourceProperty);
        set => this.SetValue(ItemsSourceProperty, value);
    }

    /// <summary>
    /// Gets or sets the template for a page; when null, data templates in scope are used.
    /// </summary>
    public IDataTemplate? ItemTemplate
    {
        get => this.GetValue(ItemTemplateProperty);
        set => this.SetValue(ItemTemplateProperty, value);
    }

    /// <summary>
    /// Gets or sets the page the stack is on, or heading to. Setting it scrolls there; scrolling updates it.
    /// </summary>
    public int ActiveIndex
    {
        get => this.GetValue(ActiveIndexProperty);
        set => this.SetValue(ActiveIndexProperty, value);
    }

    /// <summary>
    /// Gets or sets how many pages before and after the active page have controls. Any value up to
    /// <see cref="int.MaxValue"/> works: one at least as large as the number of pages realizes every page.
    /// </summary>
    public int RealizationRadius
    {
        get => this.GetValue(RealizationRadiusProperty);
        set => this.SetValue(RealizationRadiusProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether pages keep their controls once they have them, so that the state of
    /// their controls survives scrolling away. Pages are still realized lazily, within <see cref="RealizationRadius"/>
    /// of the active page or in the viewport, and still lose their controls when their item is removed or when
    /// <see cref="ItemTemplate"/> or <see cref="FillViewport"/> changes. Turning it off unrealizes the pages that are
    /// no longer needed.
    /// </summary>
    public bool KeepPagesRealized
    {
        get => this.GetValue(KeepPagesRealizedProperty);
        set => this.SetValue(KeepPagesRealizedProperty, value);
    }

    /// <summary>
    /// Gets or sets the vertical space between pages.
    /// </summary>
    public double Spacing
    {
        get => this.GetValue(SpacingProperty);
        set => this.SetValue(SpacingProperty, value);
    }

    /// <summary>
    /// Gets or sets the space around the stack. The top padding is also the gap above a snapped page.
    /// </summary>
    public Thickness Padding
    {
        get => this.GetValue(PaddingProperty);
        set => this.SetValue(PaddingProperty, value);
    }

    /// <summary>
    /// Gets or sets the largest width of a page. Pages are centered.
    /// </summary>
    public double MaxPageWidth
    {
        get => this.GetValue(MaxPageWidthProperty);
        set => this.SetValue(MaxPageWidthProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether every page is as tall as the viewport less the top and bottom padding,
    /// so that all pages have the same size and a snapped page fills the view. Content taller than that should scroll
    /// inside the page. When false, each page is as tall as its content.
    /// </summary>
    public bool FillViewport
    {
        get => this.GetValue(FillViewportProperty);
        set => this.SetValue(FillViewportProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the wheel or touchpad over a scrollable area inside a page, a list or a
    /// chat say, moves on to the next or previous page once that area has reached its end. When false, scrolling over
    /// such an area only ever scrolls the area, and <see cref="ScrollLimitFeedback"/> shows why nothing moves at its
    /// end; pages change by scrolling elsewhere on the page, with the keyboard or the scrollbar. An area whose content
    /// fits has nothing to scroll and does not count. A scroll viewer inside a page can also opt out on its own with
    /// <see cref="ScrollViewer.IsScrollChainingEnabled"/>. A control that uses the wheel without a scroll viewer, a data
    /// grid say, keeps the wheel while it uses it; what it lets through moves the stack, whatever this property says.
    /// </summary>
    public bool IsNestedScrollChainingEnabled
    {
        get => this.GetValue(IsNestedScrollChainingEnabledProperty);
        set => this.SetValue(IsNestedScrollChainingEnabledProperty, value);
    }

    /// <summary>
    /// Gets or sets the feedback shown on a scroll viewer inside a page when the wheel pushes against its end and it
    /// does not pass the wheel on.
    /// </summary>
    public ScrollLimitFeedback ScrollLimitFeedback
    {
        get => this.GetValue(ScrollLimitFeedbackProperty);
        set => this.SetValue(ScrollLimitFeedbackProperty, value);
    }

    /// <summary>
    /// Gets or sets the color of the scroll limit glow; when null, the system accent color.
    /// </summary>
    public Color? ScrollLimitColor
    {
        get => this.GetValue(ScrollLimitColorProperty);
        set => this.SetValue(ScrollLimitColorProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether scrolling animates. When false, it jumps, for tests or reduced motion,
    /// and the scroll limit feedback is a still glow.
    /// </summary>
    public bool IsAnimationEnabled
    {
        get => this.GetValue(IsAnimationEnabledProperty);
        set => this.SetValue(IsAnimationEnabledProperty, value);
    }

    /// <summary>
    /// Gets the indices of the pages that currently have live controls, ascending.
    /// </summary>
    public IReadOnlyList<int> RealizedIndices => this.panel.RealizedIndices().ToList();

    /// <summary>
    /// Gets the scroll offset of the stack.
    /// </summary>
    public double VerticalOffset => this.scrollViewer.Offset.Y;

    /// <summary>
    /// Gets a value indicating whether a scroll animation is running.
    /// </summary>
    public bool IsScrollAnimating => this.controller.IsScrollAnimating;

    /// <summary>
    /// Gets the snap geometry from the last layout.
    /// </summary>
    public PageSnapGeometry? Geometry => this.controller.Geometry;

    /// <summary>
    /// Gets the scroll viewer the pages are in.
    /// </summary>
    public ScrollViewer ScrollViewer => this.scrollViewer;

    /// <inheritdoc/>
    double IPageStackHost.ViewportHeight => this.ViewportHeightForLayout;

    /// <inheritdoc/>
    double IPageStackHost.Inset => this.Padding.Top;

    /// <inheritdoc/>
    double IPageStackHost.CurrentOffset => this.scrollViewer.Offset.Y;

    /// <inheritdoc/>
    bool IPageStackHost.CanAnimate => this.IsAnimationEnabled && TopLevel.GetTopLevel(this) is not null;

    /// <inheritdoc/>
    int IPageStackHost.LaidOutCount => this.panel.Count;

    /// <inheritdoc/>
    IReadOnlyList<double> IPageStackHost.Tops => this.panel.Tops;

    /// <inheritdoc/>
    IReadOnlyList<double> IPageStackHost.Heights => this.panel.Heights;

    /// <inheritdoc/>
    double IPageStackHost.ExtentHeight => this.panel.ExtentHeight;

    /// <summary>
    /// Gets the viewport height to leave below the last page so that it can snap to the top. None when the stack is
    /// given unbounded height, in a stack panel say: it is then as tall as its pages and never scrolls, and a trailing
    /// space based on its own height would make it grow with every layout pass.
    /// </summary>
    internal double TrailingViewportHeight => IsUsableHeight(this.measureHeight) ? this.measureHeight : 0;

    private double ViewportHeightForLayout
    {
        get
        {
            if (IsUsableHeight(this.measureHeight))
            {
                return this.measureHeight;
            }

            return this.scrollViewer.Viewport.Height > 0 ? this.scrollViewer.Viewport.Height : this.Bounds.Height;
        }
    }

    /// <summary>
    /// Gets the control showing the page at <paramref name="index"/>, if it is realized.
    /// </summary>
    /// <param name="index">The page.</param>
    /// <returns>The control, or null.</returns>
    public Control? ContainerFromIndex(int index) => this.panel.ContainerAt(index);

    /// <summary>
    /// Scrolls to the start of the page at <paramref name="index"/>.
    /// </summary>
    /// <param name="index">The page.</param>
    /// <param name="animate">Whether to animate.</param>
    public void ScrollToPage(int index, bool animate = true) => this.controller.ScrollToPage(index, animate);

    /// <summary>
    /// Moves one step toward the end: through an oversized page, or to the next page.
    /// </summary>
    public void ScrollDown() => this.controller.ScrollDown();

    /// <summary>
    /// Moves one step toward the start: through an oversized page, or to the previous page.
    /// </summary>
    public void ScrollUp() => this.controller.ScrollUp();

    /// <inheritdoc/>
    double IPageStackHost.ScrollTo(double offset)
    {
        this.scrollViewer.SetCurrentValue(ScrollViewer.OffsetProperty, new Vector(this.scrollViewer.Offset.X, offset));
        return this.scrollViewer.Offset.Y;
    }

    /// <inheritdoc/>
    void IPageStackHost.SetItems(IReadOnlyList<object?> items, int[] map) => this.panel.SetItems(items, map);

    /// <inheritdoc/>
    void IPageStackHost.ApplyRealization(bool[] plan) => this.panel.ApplyRealization(plan);

    /// <inheritdoc/>
    bool IPageStackHost.IsRealized(int index) => this.panel.IsRealized(index);

    /// <inheritdoc/>
    bool IPageStackHost.RequestFrame()
    {
        if (TopLevel.GetTopLevel(this) is not { } topLevel)
        {
            return false;
        }

        topLevel.RequestAnimationFrame(this.controller.OnFrame);
        return true;
    }

    /// <inheritdoc/>
    void IPageStackHost.StartSettleTimer() => this.settleTimer.Start();

    /// <inheritdoc/>
    void IPageStackHost.StopSettleTimer() => this.settleTimer.Stop();

    /// <inheritdoc/>
    void IPageStackHost.OnActiveIndexChanged(int index)
    {
        this.updatingActiveIndex = true;
        try
        {
            this.SetCurrentValue(ActiveIndexProperty, index);
        }
        finally
        {
            this.updatingActiveIndex = false;
        }
    }

    internal void OnPageRealized(int index, object? item, Control container) =>
        this.PageRealized?.Invoke(this, new PageStackPageEventArgs(index, item, container));

    internal void OnPageUnrealized(int index, object? item, Control container) =>
        this.PageUnrealized?.Invoke(this, new PageStackPageEventArgs(index, item, container));

    internal void OnPanelArranged() => this.controller.OnPanelArranged();

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var height = IsUsableHeight(availableSize.Height) ? availableSize.Height : double.NaN;
        if (!SameHeight(height, this.measureHeight))
        {
            // The trailing space below the last page depends on the viewport height; the panel is measured with an
            // unbounded height, so it would not be measured again on its own.
            this.measureHeight = height;
            this.panel.InvalidateMeasure();
        }

        this.scrollViewer.Measure(availableSize);
        this.scrollLimitIndicator.Measure(availableSize);
        return this.scrollViewer.DesiredSize;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        this.scrollViewer.Arrange(new Rect(finalSize));
        this.scrollLimitIndicator.Arrange(new Rect(finalSize));
        return finalSize;
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ItemsSourceProperty)
        {
            this.ObserveCollection(change.GetNewValue<IEnumerable?>());
            this.controller.ResetItems(this.Snapshot());
        }
        else if (change.Property == ActiveIndexProperty)
        {
            if (!this.updatingActiveIndex)
            {
                this.controller.OnActiveIndexSet(change.GetNewValue<int>());
            }
        }
        else if (change.Property == ItemTemplateProperty || change.Property == FillViewportProperty)
        {
            this.panel.UnrealizeAll();
            this.controller.UpdateRealization();
        }
        else if (change.Property == RealizationRadiusProperty || change.Property == KeepPagesRealizedProperty)
        {
            this.controller.UpdateRealization();
        }
        else if (change.Property == SpacingProperty
            || change.Property == PaddingProperty
            || change.Property == MaxPageWidthProperty)
        {
            this.panel.InvalidateMeasure();
        }
        else if (change.Property == ScrollLimitFeedbackProperty && change.GetNewValue<ScrollLimitFeedback>() == ScrollLimitFeedback.None)
        {
            this.scrollLimitIndicator.Clear();
        }
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // Detached while between pages, by free scrolling: come to rest once laid out again.
        Dispatcher.UIThread.Post(this.controller.SettleNow, DispatcherPriority.Loaded);
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        this.scrollLimitIndicator.Clear();
        this.controller.OnDetached();
    }

    private static bool IsUsableHeight(double height) => !double.IsNaN(height) && !double.IsInfinity(height) && height > 0;

    private static bool SameHeight(double a, double b) =>
        (double.IsNaN(a) && double.IsNaN(b)) || Math.Abs(a - b) <= 0.01;

    private static bool IsMultilineTextBox(object? source) => source is TextBox { AcceptsReturn: true };

    // Ctrl zooms and Shift scrolls sideways, neither of which moves the stack.
    private static bool IsIgnoredWheel(PointerWheelEventArgs e) =>
        (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Shift)) != 0 || Math.Abs(e.Delta.Y) < double.Epsilon;

    private IReadOnlyList<object?> Snapshot() =>
        this.ItemsSource is null ? Array.Empty<object?>() : this.ItemsSource.Cast<object?>().ToList();

    private void ObserveCollection(IEnumerable? source)
    {
        if (this.observedCollection is not null)
        {
            this.observedCollection.CollectionChanged -= this.OnSourceCollectionChanged;
        }

        this.observedCollection = source as INotifyCollectionChanged;
        if (this.observedCollection is not null)
        {
            this.observedCollection.CollectionChanged += this.OnSourceCollectionChanged;
        }
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        this.controller.ChangeItems(this.Snapshot(), e);

    private void OnSettleTimerTick(object? sender, EventArgs e) => this.controller.OnSettleTimerElapsed();

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e) =>
        this.controller.OnScrollChanged(e.ViewportDelta.Y != 0 || e.ExtentDelta.Y != 0);

    /// <summary>
    /// Judges the wheel on its way down, before anything inside a page sees it: a scroll viewer inside the page with
    /// something to scroll gets it, one at its end that does not chain stops it, and over the stack's own scrollbar or
    /// the space between pages the stack moves. Over anything else in a page the decision waits for
    /// <see cref="OnPanelPointerWheelChanged"/>, so that a control there can use the wheel first, unless a scroll viewer
    /// on the way could still take it.
    /// </summary>
    private void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        this.deferredWheel = null;
        if (IsIgnoredWheel(e))
        {
            return;
        }

        if (e.Source is not Visual source || !this.IsInsideOwnScrollViewer(source))
        {
            // In a popup, say: not the stack's. Popup events are routed on to the popup's owner, so they come here.
            return;
        }

        var (nested, scroller, passedScrollable) = this.NestedScrollerState(source, e.Delta.Y);
        var direction = e.Delta.Y < 0 ? +1 : -1;
        if (this.scrollLimitIndicator.IsActive
            && (nested != NestedScroll.AtLimit || !ReferenceEquals(scroller, this.scrollLimitIndicator.Scroller) || direction != this.scrollLimitIndicator.Direction))
        {
            // Scrolling the other way, or somewhere else: the end is no longer what the user is pushing against.
            this.scrollLimitIndicator.Clear();
        }

        // A scroll viewer on the way that judged None may still take the wheel, scrolling its last half pixel say, and so
        // swallow a notch meant for the stack: there the stack decides now, by offsets, rather than waiting.
        if (nested == NestedScroll.None && !passedScrollable && this.panel.IndexOfContainerContaining(source) >= 0)
        {
            this.deferredWheel = e;
            return;
        }

        var result = this.controller.OnWheel(e.Delta.Y, e.Timestamp, nested);
        if (result == WheelResult.NotHandled && nested == NestedScroll.CanScroll)
        {
            // The scroll viewer inside the page scrolls; should it leave the wheel unhandled, the panel takes it.
            return;
        }

        // Whatever else the stack made of it, the wheel is never for its own scroll viewer, which would scroll natively
        // and fight the snapping: the stack moves only through the controller.
        e.Handled = true;
        if (result == WheelResult.BlockedAtNestedLimit && scroller is not null)
        {
            if (this.ScrollLimitFeedback != ScrollLimitFeedback.None)
            {
                this.scrollLimitIndicator.Push(scroller, direction, this.IsAnimationEnabled);
            }

            this.ScrollLimitReached?.Invoke(this, new ScrollLimitReachedEventArgs(scroller, direction));
        }
    }

    /// <summary>
    /// Sees the wheel on its way up from inside a page, before the stack's own scroll viewer does: a wheel deferred by
    /// <see cref="OnPointerWheelChanged"/> that no control in the page handled moves the stack. Whatever reaches here
    /// unhandled is never left to the stack's own scroll viewer, which would scroll natively and fight the snapping.
    /// </summary>
    private void OnPanelPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        var deferred = ReferenceEquals(e, this.deferredWheel);
        this.deferredWheel = null;
        if (e.Handled || IsIgnoredWheel(e))
        {
            // A control inside the page used the wheel itself, a data grid or a focused numeric up-down say.
            return;
        }

        if (deferred)
        {
            this.controller.OnWheel(e.Delta.Y, e.Timestamp, NestedScroll.None);
        }

        // Otherwise a scroll viewer in the page that could scroll did not take it, or it came from a popup.
        e.Handled = true;
    }

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        var ctrl = (e.KeyModifiers & KeyModifiers.Control) != 0;
        var ownsKeys = !this.ConsumesNavigationKeys(e.Source);
        PageStackKey? key = e.Key switch
        {
            Key.PageDown when !IsMultilineTextBox(e.Source) => PageStackKey.PageDown,
            Key.PageUp when !IsMultilineTextBox(e.Source) => PageStackKey.PageUp,
            Key.Down when ownsKeys && !ctrl => PageStackKey.Down,
            Key.Up when ownsKeys && !ctrl => PageStackKey.Up,
            Key.Home when ownsKeys || ctrl => PageStackKey.Home,
            Key.End when ownsKeys || ctrl => PageStackKey.End,
            _ => null,
        };

        if (key is { } pageKey && this.controller.OnKey(pageKey))
        {
            e.Handled = true;
        }
    }

    private void OnPointerPressedTunnel(object? sender, PointerPressedEventArgs e)
    {
        // Clicking empty page space should still give the stack keyboard focus for Page Up/Down.
        if (!this.IsKeyboardFocusWithin)
        {
            this.Focus();
        }
    }

    private void OnThumbDragStarted(object? sender, VectorEventArgs e)
    {
        if (this.IsOwnScrollPart(e.Source))
        {
            this.controller.OnThumbDragStarted();
        }
    }

    private void OnThumbDragCompleted(object? sender, VectorEventArgs e)
    {
        if (this.IsOwnScrollPart(e.Source))
        {
            this.controller.OnThumbDragCompleted();
        }
    }

    private void OnScrollGesture(object? sender, ScrollGestureEventArgs e)
    {
        if (this.IsOwnScrollPart(e.Source))
        {
            this.controller.OnGestureStarted();
        }
    }

    private void OnScrollGestureEnded(object? sender, ScrollGestureEndedEventArgs e)
    {
        if (this.IsOwnScrollPart(e.Source))
        {
            this.controller.OnGestureEnded();
        }
    }

    private void OnScrollViewerTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        if (this.verticalScrollBar is not null)
        {
            this.verticalScrollBar.Scroll -= this.OnScrollBarScroll;
        }

        this.verticalScrollBar = e.NameScope.Find<ScrollBar>("PART_VerticalScrollBar");
        if (this.verticalScrollBar is not null)
        {
            this.verticalScrollBar.Scroll += this.OnScrollBarScroll;
        }
    }

    private void OnScrollBarScroll(object? sender, ScrollEventArgs e)
    {
        switch (e.ScrollEventType)
        {
            case ScrollEventType.SmallIncrement:
                this.controller.OnScrollBarStep(+1, large: false);
                break;
            case ScrollEventType.SmallDecrement:
                this.controller.OnScrollBarStep(-1, large: false);
                break;
            case ScrollEventType.LargeIncrement:
                this.controller.OnScrollBarStep(+1, large: true);
                break;
            case ScrollEventType.LargeDecrement:
                this.controller.OnScrollBarStep(-1, large: true);
                break;
        }
    }

    private void OnRequestBringIntoView(object? sender, RequestBringIntoViewEventArgs e)
    {
        if (e.TargetObject is not { } target)
        {
            return;
        }

        var index = this.panel.IndexOfContainerContaining(target);
        var topLeft = target.TranslatePoint(e.TargetRect.TopLeft, this.panel);
        var bottomRight = target.TranslatePoint(e.TargetRect.BottomRight, this.panel);
        if (index < 0 || topLeft is null || bottomRight is null)
        {
            return;
        }

        if (this.controller.BringIntoView(index, topLeft.Value.Y, bottomRight.Value.Y))
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Gets a value indicating whether <paramref name="source"/> is a scroll bar, thumb or presenter of this stack's own
    /// scroll viewer.
    /// </summary>
    private bool IsOwnScrollPart(object? source) =>
        source is Visual visual
        && (ReferenceEquals(visual, this.scrollViewer) || ReferenceEquals(visual.FindAncestorOfType<ScrollViewer>(), this.scrollViewer))
        && this.panel.IndexOfContainerContaining(visual) < 0;

    /// <summary>
    /// Gets a value indicating whether <paramref name="visual"/> is in this stack's scroll viewer, rather than in a
    /// popup opened from a page.
    /// </summary>
    private bool IsInsideOwnScrollViewer(Visual visual) =>
        ReferenceEquals(visual, this.scrollViewer) || this.scrollViewer.IsVisualAncestorOf(visual);

    /// <summary>
    /// Tells what a scroll viewer inside a page, under the pointer, makes of the wheel: the innermost one with
    /// something to scroll in that direction gets it; one at its end that does not chain stops it; otherwise the stack
    /// does.
    /// </summary>
    /// <returns>What happens to the wheel, the scroll viewer it happens in, and whether the route passed a scroll viewer
    /// that may take the wheel itself, and mark it handled, even though it was judged to have nothing to scroll.</returns>
    private (NestedScroll State, ScrollViewer? Scroller, bool PassedScrollable) NestedScrollerState(object? source, double notches)
    {
        var passedScrollable = false;
        for (var current = source as Visual; current is not null && !ReferenceEquals(current, this.scrollViewer); current = current.GetVisualParent())
        {
            if (current is not ScrollViewer nested)
            {
                continue;
            }

            // Its presenter scrolls on any vertical overflow, however small, and without chaining claims the wheel even
            // when it only scrolls sideways. One with nothing to scroll, inside every TextBox say, does not count.
            var overflowsHorizontally = nested.Extent.Width > nested.Viewport.Width;
            passedScrollable |= nested.Extent.Height > nested.Viewport.Height || (overflowsHorizontally && !nested.IsScrollChainingEnabled);
            var chains = this.IsNestedScrollChainingEnabled && nested.IsScrollChainingEnabled;
            var state = PageStackController.EvaluateNestedScroller(nested.Offset.Y, nested.Extent.Height, nested.Viewport.Height, notches, chains);
            if (state != NestedScroll.None)
            {
                return (state, nested, passedScrollable);
            }
        }

        return (NestedScroll.None, null, passedScrollable);
    }

    /// <summary>
    /// Gets a value indicating whether the focused element uses arrow keys, Home and End itself.
    /// </summary>
    private bool ConsumesNavigationKeys(object? source)
    {
        for (var current = source as Visual; current is not null && !ReferenceEquals(current, this); current = current.GetVisualParent())
        {
            if (current is TextBox or RangeBase or ComboBox or SelectingItemsControl or TreeView or NumericUpDown or CalendarDatePicker or DatePicker or TimePicker)
            {
                return true;
            }
        }

        return false;
    }
}
