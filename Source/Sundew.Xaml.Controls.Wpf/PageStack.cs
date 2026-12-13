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
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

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
/// <item>Elsewhere in a page, a control that uses the wheel itself, marking it handled, keeps it, and the stack does not
/// move. A scroll viewer with nothing to scroll, the one inside a text box say, does not count as using it.</item>
/// </list>
/// </remarks>
public class PageStack : Control, IPageStackHost
{
    /// <summary>
    /// Identifies the <see cref="ItemsSource"/> property.
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable), typeof(PageStack), new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>
    /// Identifies the <see cref="ItemTemplate"/> property.
    /// </summary>
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(
        nameof(ItemTemplate), typeof(DataTemplate), typeof(PageStack), new FrameworkPropertyMetadata(null, OnPageViewChanged));

    /// <summary>
    /// Identifies the <see cref="ActiveIndex"/> property.
    /// </summary>
    public static readonly DependencyProperty ActiveIndexProperty = DependencyProperty.Register(
        nameof(ActiveIndex), typeof(int), typeof(PageStack), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnActiveIndexChanged));

    /// <summary>
    /// Identifies the <see cref="RealizationRadius"/> property.
    /// </summary>
    public static readonly DependencyProperty RealizationRadiusProperty = DependencyProperty.Register(
        nameof(RealizationRadius), typeof(int), typeof(PageStack), new FrameworkPropertyMetadata(2, OnRealizationChanged), value => value is int radius && radius >= 0);

    /// <summary>
    /// Identifies the <see cref="KeepPagesRealized"/> property.
    /// </summary>
    public static readonly DependencyProperty KeepPagesRealizedProperty = DependencyProperty.Register(
        nameof(KeepPagesRealized), typeof(bool), typeof(PageStack), new FrameworkPropertyMetadata(false, OnRealizationChanged));

    /// <summary>
    /// Identifies the <see cref="Spacing"/> property.
    /// </summary>
    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
        nameof(Spacing), typeof(double), typeof(PageStack), new FrameworkPropertyMetadata(24d, OnPanelLayoutChanged));

    /// <summary>
    /// Identifies the <see cref="MaxPageWidth"/> property.
    /// </summary>
    public static readonly DependencyProperty MaxPageWidthProperty = DependencyProperty.Register(
        nameof(MaxPageWidth), typeof(double), typeof(PageStack), new FrameworkPropertyMetadata(960d, OnPanelLayoutChanged));

    /// <summary>
    /// Identifies the <see cref="FillViewport"/> property.
    /// </summary>
    public static readonly DependencyProperty FillViewportProperty = DependencyProperty.Register(
        nameof(FillViewport), typeof(bool), typeof(PageStack), new FrameworkPropertyMetadata(false, OnPageViewChanged));

    /// <summary>
    /// Identifies the <see cref="IsNestedScrollChainingEnabled"/> property.
    /// </summary>
    public static readonly DependencyProperty IsNestedScrollChainingEnabledProperty = DependencyProperty.Register(
        nameof(IsNestedScrollChainingEnabled), typeof(bool), typeof(PageStack), new FrameworkPropertyMetadata(true));

    /// <summary>
    /// Identifies the <see cref="ScrollLimitFeedback"/> property.
    /// </summary>
    public static readonly DependencyProperty ScrollLimitFeedbackProperty = DependencyProperty.Register(
        nameof(ScrollLimitFeedback), typeof(ScrollLimitFeedback), typeof(PageStack), new FrameworkPropertyMetadata(ScrollLimitFeedback.Scrollbar, OnScrollLimitFeedbackChanged));

    /// <summary>
    /// Identifies the <see cref="ScrollLimitColor"/> property.
    /// </summary>
    public static readonly DependencyProperty ScrollLimitColorProperty = DependencyProperty.Register(
        nameof(ScrollLimitColor), typeof(Color?), typeof(PageStack), new FrameworkPropertyMetadata(null, OnScrollLimitColorChanged));

    /// <summary>
    /// Identifies the <see cref="IsAnimationEnabled"/> property.
    /// </summary>
    public static readonly DependencyProperty IsAnimationEnabledProperty = DependencyProperty.Register(
        nameof(IsAnimationEnabled), typeof(bool), typeof(PageStack), new FrameworkPropertyMetadata(true));

    /// <summary>
    /// Identifies the IsScrollChainingEnabled attached property.
    /// </summary>
    public static readonly DependencyProperty IsScrollChainingEnabledProperty = DependencyProperty.RegisterAttached(
        "IsScrollChainingEnabled", typeof(bool), typeof(PageStack), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.Inherits));

    private readonly ScrollViewer scrollViewer;
    private readonly PageStackPanel panel;
    private readonly ScrollLimitIndicator scrollLimitIndicator;
    private readonly DispatcherTimer settleTimer;
    private readonly PageStackController controller;
    private readonly List<(IInputElement Element, MouseWheelEventHandler Handler)> wheelProbes = new();
    private INotifyCollectionChanged? observedCollection;
    private bool updatingActiveIndex;

    // The height the stack was measured with: the viewport height for this layout pass, before the scroll viewer knows it.
    private double measureHeight = double.NaN;

    // ScrollToVerticalOffset only queues the change, and the scroll viewer applies it at its next layout. Until it
    // reports the change, the offset it was told to go to is the current one: reading the old offset in between would
    // make the controller take its own scrolling for the user's.
    private double? pendingScroll;

    // One frame of the controller's animation at a time.
    private bool frameRequested;
    private TimeSpan lastRenderingTime = TimeSpan.MinValue;

    // Wheel timestamps are milliseconds in an int that wraps: counted on in a ulong instead.
    private bool hasWheelTimestamp;
    private int lastWheelTimestamp;
    private ulong wheelClock;

    // The wheel event, by its timestamp, that the preview left to the controls in a page, and what the probes around
    // the scroll viewers on its way up saw: whether it was handled just before the scroll viewer they wait on, and
    // whether one of those scroll viewers marked it handled itself.
    private int? deferredWheelTimestamp;
    private bool? handledBeforeScrollViewer;
    private bool wheelTakenByScrollViewer;

    static PageStack()
    {
        // No theme template: the stack makes its own visual children.
        DefaultStyleKeyProperty.OverrideMetadata(typeof(PageStack), new FrameworkPropertyMetadata(typeof(PageStack)));
        FocusableProperty.OverrideMetadata(typeof(PageStack), new FrameworkPropertyMetadata(true));
        PaddingProperty.OverrideMetadata(typeof(PageStack), new FrameworkPropertyMetadata(new Thickness(24), OnPanelLayoutChanged));
        BackgroundProperty.OverrideMetadata(typeof(PageStack), new FrameworkPropertyMetadata(Brushes.Transparent, FrameworkPropertyMetadataOptions.AffectsRender));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PageStack"/> class.
    /// </summary>
    public PageStack()
    {
        this.controller = new PageStackController(this);
        this.panel = new PageStackPanel(this);

        // Physical scrolling, so that offsets are in the same units as the page geometry.
        this.scrollViewer = new ScrollViewer
        {
            Content = this.panel,
            CanContentScroll = false,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            PanningMode = PanningMode.VerticalOnly,
            Focusable = false,
            IsTabStop = false,
            Background = Brushes.Transparent,
        };
        this.scrollLimitIndicator = new ScrollLimitIndicator(this);

        this.AddLogicalChild(this.scrollViewer);
        this.AddVisualChild(this.scrollViewer);
        this.AddVisualChild(this.scrollLimitIndicator);

        this.scrollViewer.ScrollChanged += this.OnScrollChanged;
        this.scrollViewer.PreviewMouseWheel += this.OnPreviewMouseWheel;

        // On the way up the panel comes before the stack's own scroll viewer, which would otherwise scroll natively. It
        // also sees the wheel a scroll viewer in a page with nothing to scroll marked handled, to tell that from a control
        // that used it.
        this.panel.AddHandler(MouseWheelEvent, new MouseWheelEventHandler(this.OnPanelMouseWheel), handledEventsToo: true);
        this.scrollViewer.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler(this.OnThumbDragStarted), handledEventsToo: true);
        this.scrollViewer.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler(this.OnThumbDragCompleted), handledEventsToo: true);
        this.scrollViewer.AddHandler(ManipulationStartedEvent, new EventHandler<ManipulationStartedEventArgs>(this.OnManipulationStarted), handledEventsToo: true);
        this.scrollViewer.AddHandler(ManipulationCompletedEvent, new EventHandler<ManipulationCompletedEventArgs>(this.OnManipulationCompleted), handledEventsToo: true);
        CommandManager.AddPreviewExecutedHandler(this.scrollViewer, this.OnPreviewScrollBarCommand);
        this.panel.AddHandler(RequestBringIntoViewEvent, new RequestBringIntoViewEventHandler(this.OnRequestBringIntoView));
        this.AddHandler(ManipulationBoundaryFeedbackEvent, new EventHandler<ManipulationBoundaryFeedbackEventArgs>(OnManipulationBoundaryFeedback), handledEventsToo: true);
        this.AddHandler(PreviewKeyDownEvent, new KeyEventHandler(this.OnPreviewKeyDown));
        this.AddHandler(PreviewMouseDownEvent, new MouseButtonEventHandler(this.OnPreviewMouseDown), handledEventsToo: true);
        this.Loaded += this.OnLoaded;
        this.Unloaded += this.OnUnloaded;

        this.settleTimer = new DispatcherTimer { Interval = PageStackController.SettleDelay };
        this.settleTimer.Tick += this.OnSettleTimerTick;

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
        get => (IEnumerable?)this.GetValue(ItemsSourceProperty);
        set => this.SetValue(ItemsSourceProperty, value);
    }

    /// <summary>
    /// Gets or sets the template for a page; when null, data templates in scope are used.
    /// </summary>
    public DataTemplate? ItemTemplate
    {
        get => (DataTemplate?)this.GetValue(ItemTemplateProperty);
        set => this.SetValue(ItemTemplateProperty, value);
    }

    /// <summary>
    /// Gets or sets the page the stack is on, or heading to. Setting it scrolls there; scrolling updates it.
    /// </summary>
    public int ActiveIndex
    {
        get => (int)this.GetValue(ActiveIndexProperty);
        set => this.SetValue(ActiveIndexProperty, value);
    }

    /// <summary>
    /// Gets or sets how many pages before and after the active page have controls. Any value up to
    /// <see cref="int.MaxValue"/> works: one at least as large as the number of pages realizes every page.
    /// </summary>
    public int RealizationRadius
    {
        get => (int)this.GetValue(RealizationRadiusProperty);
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
        get => (bool)this.GetValue(KeepPagesRealizedProperty);
        set => this.SetValue(KeepPagesRealizedProperty, value);
    }

    /// <summary>
    /// Gets or sets the vertical space between pages.
    /// </summary>
    public double Spacing
    {
        get => (double)this.GetValue(SpacingProperty);
        set => this.SetValue(SpacingProperty, value);
    }

    /// <summary>
    /// Gets or sets the largest width of a page. Pages are centered.
    /// </summary>
    public double MaxPageWidth
    {
        get => (double)this.GetValue(MaxPageWidthProperty);
        set => this.SetValue(MaxPageWidthProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether every page is as tall as the viewport less the top and bottom padding,
    /// so that all pages have the same size and a snapped page fills the view. Content taller than that should scroll
    /// inside the page. When false, each page is as tall as its content.
    /// </summary>
    public bool FillViewport
    {
        get => (bool)this.GetValue(FillViewportProperty);
        set => this.SetValue(FillViewportProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the wheel or touchpad over a scrollable area inside a page, a list or a
    /// chat say, moves on to the next or previous page once that area has reached its end. When false, scrolling over
    /// such an area only ever scrolls the area, and <see cref="ScrollLimitFeedback"/> shows why nothing moves at its
    /// end; pages change by scrolling elsewhere on the page, with the keyboard or the scrollbar. An area whose content
    /// fits has nothing to scroll and does not count. A scroll viewer inside a page can also opt out on its own with
    /// the IsScrollChainingEnabled attached property, see <see cref="SetIsScrollChainingEnabled"/>.
    /// </summary>
    public bool IsNestedScrollChainingEnabled
    {
        get => (bool)this.GetValue(IsNestedScrollChainingEnabledProperty);
        set => this.SetValue(IsNestedScrollChainingEnabledProperty, value);
    }

    /// <summary>
    /// Gets or sets the feedback shown on a scroll viewer inside a page when the wheel pushes against its end and it
    /// does not pass the wheel on.
    /// </summary>
    public ScrollLimitFeedback ScrollLimitFeedback
    {
        get => (ScrollLimitFeedback)this.GetValue(ScrollLimitFeedbackProperty);
        set => this.SetValue(ScrollLimitFeedbackProperty, value);
    }

    /// <summary>
    /// Gets or sets the color of the scroll limit glow; when null, the system accent color (SystemColors.AccentColor)
    /// on .NET 9 and later, and the DWM colorization color (SystemParameters.WindowGlassColor), which Windows derives
    /// from the accent color, on earlier targets and .NET Framework. The system color is read each time the glow is
    /// drawn, so it follows a change in the settings.
    /// </summary>
    public Color? ScrollLimitColor
    {
        get => (Color?)this.GetValue(ScrollLimitColorProperty);
        set => this.SetValue(ScrollLimitColorProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether scrolling animates. When false, it jumps, for tests or reduced motion,
    /// and the scroll limit feedback is a still glow.
    /// </summary>
    public bool IsAnimationEnabled
    {
        get => (bool)this.GetValue(IsAnimationEnabledProperty);
        set => this.SetValue(IsAnimationEnabledProperty, value);
    }

    /// <summary>
    /// Gets the indices of the pages that currently have live controls, ascending.
    /// </summary>
    public IReadOnlyList<int> RealizedIndices => this.panel.RealizedIndices().ToList();

    /// <summary>
    /// Gets the scroll offset of the stack. While a change the stack made waits for the scroll viewer's next layout,
    /// this is the offset it is heading to.
    /// </summary>
    public double VerticalOffset => this.CurrentOffset;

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
    double IPageStackHost.CurrentOffset => this.CurrentOffset;

    /// <inheritdoc/>
    bool IPageStackHost.CanAnimate => this.IsAnimationEnabled && PresentationSource.FromVisual(this) is not null;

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

    /// <inheritdoc/>
    protected override int VisualChildrenCount => 2;

    /// <inheritdoc/>
    protected override IEnumerator LogicalChildren => new object[] { this.scrollViewer }.GetEnumerator();

    private double ViewportHeightForLayout
    {
        get
        {
            if (IsUsableHeight(this.measureHeight))
            {
                return this.measureHeight;
            }

            return this.scrollViewer.ViewportHeight > 0 ? this.scrollViewer.ViewportHeight : this.ActualHeight;
        }
    }

    /// <summary>
    /// Gets the scroll offset: the one the scroll viewer was last told to go to while it has not got there yet,
    /// otherwise the one its content presenter arranged the pages at, which is ahead of the scroll viewer's own
    /// <see cref="ScrollViewer.VerticalOffset"/> during layout.
    /// </summary>
    private double CurrentOffset
    {
        get
        {
            if (this.pendingScroll is { } pending)
            {
                return pending;
            }

            return this.ScrollInfo is { } scrollInfo ? scrollInfo.VerticalOffset : this.scrollViewer.VerticalOffset;
        }
    }

    /// <summary>
    /// Gets what scrolls the pages: the scroll viewer's content presenter, which the panel is the child of.
    /// </summary>
    private IScrollInfo? ScrollInfo => VisualTreeHelper.GetParent(this.panel) as IScrollInfo;

    /// <summary>
    /// Gets whether a scroll viewer inside a page passes the wheel on to the stack once it has reached its end. The
    /// value is inherited, so it can be set on a list or any element around a scroll viewer as well as on the scroll
    /// viewer itself.
    /// </summary>
    /// <param name="element">The scroll viewer, or an element around it.</param>
    /// <returns><c>true</c> if it chains, which is the default.</returns>
    public static bool GetIsScrollChainingEnabled(DependencyObject element)
    {
        if (element is null)
        {
            throw new ArgumentNullException(nameof(element));
        }

        return (bool)element.GetValue(IsScrollChainingEnabledProperty);
    }

    /// <summary>
    /// Sets whether a scroll viewer inside a page passes the wheel on to the stack once it has reached its end. When
    /// false, the wheel at its end moves nothing, and <see cref="ScrollLimitFeedback"/> shows why, even when
    /// <see cref="IsNestedScrollChainingEnabled"/> is on.
    /// </summary>
    /// <param name="element">The scroll viewer, or an element around it.</param>
    /// <param name="value">Whether it chains.</param>
    public static void SetIsScrollChainingEnabled(DependencyObject element, bool value)
    {
        if (element is null)
        {
            throw new ArgumentNullException(nameof(element));
        }

        element.SetValue(IsScrollChainingEnabledProperty, value);
    }

    /// <summary>
    /// Gets the control showing the page at <paramref name="index"/>, if it is realized.
    /// </summary>
    /// <param name="index">The page.</param>
    /// <returns>The control, or null.</returns>
    public FrameworkElement? ContainerFromIndex(int index) => this.panel.ContainerAt(index);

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
        this.scrollViewer.ScrollToVerticalOffset(offset);

        // The content presenter clamps against its own extent and viewport when it applies the change, and those are
        // current even in the middle of a layout pass, unlike the scroll viewer's ScrollableHeight.
        double scrollable;
        if (this.ScrollInfo is { } scrollInfo)
        {
            scrollable = Math.Max(0, scrollInfo.ExtentHeight - scrollInfo.ViewportHeight);
        }
        else
        {
            scrollable = this.scrollViewer.ScrollableHeight;
        }

        var target = Math.Max(0, Math.Min(offset, scrollable));
        this.pendingScroll = target;
        return target;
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
        if (PresentationSource.FromVisual(this) is null)
        {
            return false;
        }

        if (!this.frameRequested)
        {
            this.frameRequested = true;
            CompositionTarget.Rendering += this.OnRendering;
        }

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

    /// <summary>
    /// Gets the parent of <paramref name="element"/>: its visual parent, or for content elements, which have none,
    /// its logical parent.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The parent, or null at the root of a tree.</returns>
    internal static DependencyObject? ParentOf(DependencyObject element)
    {
        if (element is Visual or System.Windows.Media.Media3D.Visual3D)
        {
            return VisualTreeHelper.GetParent(element);
        }

        return LogicalTreeHelper.GetParent(element);
    }

    internal void OnPageRealized(int index, object? item, FrameworkElement container) =>
        this.PageRealized?.Invoke(this, new PageStackPageEventArgs(index, item, container));

    internal void OnPageUnrealized(int index, object? item, FrameworkElement container) =>
        this.PageUnrealized?.Invoke(this, new PageStackPageEventArgs(index, item, container));

    internal void OnPanelArranged() => this.controller.OnPanelArranged();

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index)
    {
        return index switch
        {
            0 => this.scrollViewer,
            1 => this.scrollLimitIndicator,
            _ => throw new ArgumentOutOfRangeException(nameof(index)),
        };
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size constraint)
    {
        var height = IsUsableHeight(constraint.Height) ? constraint.Height : double.NaN;
        if (!SameHeight(height, this.measureHeight))
        {
            // The trailing space below the last page depends on the viewport height; the panel is measured with an
            // unbounded height, so it would not be measured again on its own.
            this.measureHeight = height;
            this.panel.InvalidateMeasure();
        }

        this.scrollViewer.Measure(constraint);
        this.scrollLimitIndicator.Measure(constraint);
        return this.scrollViewer.DesiredSize;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        this.scrollViewer.Arrange(new Rect(arrangeBounds));
        this.scrollLimitIndicator.Arrange(new Rect(arrangeBounds));
        return arrangeBounds;
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (drawingContext is null)
        {
            throw new ArgumentNullException(nameof(drawingContext));
        }

        // A background, transparent by default, so that the stack takes clicks wherever it is.
        if (this.Background is { } background)
        {
            drawingContext.DrawRectangle(background, null, new Rect(this.RenderSize));
        }
    }

    private static bool IsUsableHeight(double height) => !double.IsNaN(height) && !double.IsInfinity(height) && height > 0;

    private static bool SameHeight(double a, double b) =>
        (double.IsNaN(a) && double.IsNaN(b)) || Math.Abs(a - b) <= 0.01;

    private static bool IsMultilineTextBox(object? source) => source is TextBoxBase { AcceptsReturn: true };

    /// <summary>
    /// Gets the next element to look at for a scroll viewer under the pointer: the parent, as <see cref="ParentOf"/>
    /// gives it, except between a flow document and the rich text box or document viewer showing it.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The parent, or the scroll viewer the document scrolls in.</returns>
    private static DependencyObject? WheelParentOf(DependencyObject element)
    {
        // Over its text the mouse reports the document, or a run in it, as the source, and a document's logical parent
        // is the control showing it, which skips the scroll viewer in that control's template that the document
        // actually scrolls in. That scroll viewer is what the wheel moves, so it is the one to evaluate.
        var parent = ParentOf(element);
        if (element is FlowDocument
            && parent is Control { Template: { } template } host
            && template.FindName("PART_ContentHost", host) is ScrollViewer contentHost)
        {
            return contentHost;
        }

        return parent;
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var stack = (PageStack)d;
        stack.ObserveCollection(e.NewValue as IEnumerable);
        stack.controller.ResetItems(stack.Snapshot());
    }

    private static void OnActiveIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var stack = (PageStack)d;
        if (!stack.updatingActiveIndex)
        {
            stack.controller.OnActiveIndexSet((int)e.NewValue);
        }
    }

    private static void OnPageViewChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var stack = (PageStack)d;
        stack.panel.UnrealizeAll();
        stack.panel.InvalidateMeasure();
        stack.controller.UpdateRealization();
    }

    private static void OnRealizationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((PageStack)d).controller.UpdateRealization();

    private static void OnPanelLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((PageStack)d).panel.InvalidateMeasure();

    private static void OnScrollLimitFeedbackChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is ScrollLimitFeedback.None)
        {
            ((PageStack)d).scrollLimitIndicator.Clear();
        }
    }

    private static void OnScrollLimitColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((PageStack)d).scrollLimitIndicator.Redraw();

    private static void OnManipulationBoundaryFeedback(object? sender, ManipulationBoundaryFeedbackEventArgs e)
    {
        // Panning past the end of the stack, or of a scroll viewer inside a page, would otherwise make the whole
        // window jolt.
        e.Handled = true;
    }

    private IReadOnlyList<object?> Snapshot() =>
        this.ItemsSource is null ? Array.Empty<object?>() : this.ItemsSource.Cast<object?>().ToList();

    private void ObserveCollection(IEnumerable? source)
    {
        if (this.observedCollection is not null)
        {
            CollectionChangedEventManager.RemoveHandler(this.observedCollection, this.OnSourceCollectionChanged);
        }

        // Weakly, so that a collection that outlives the view does not keep the stack alive.
        this.observedCollection = source as INotifyCollectionChanged;
        if (this.observedCollection is not null)
        {
            CollectionChangedEventManager.AddHandler(this.observedCollection, this.OnSourceCollectionChanged);
        }
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        this.controller.ChangeItems(this.Snapshot(), e);

    private void OnSettleTimerTick(object? sender, EventArgs e) => this.controller.OnSettleTimerElapsed();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Detached while between pages, by free scrolling: come to rest once laid out again.
        this.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(this.controller.SettleNow));
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        this.scrollLimitIndicator.Clear();
        this.StopFrames();
        this.controller.OnDetached();
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        var now = e is RenderingEventArgs rendering ? rendering.RenderingTime : TimeSpan.Zero;

        // WPF may raise Rendering more than once for the same frame: wait for a new one, or the animation would
        // compute the same position twice.
        if (now == this.lastRenderingTime)
        {
            return;
        }

        this.lastRenderingTime = now;
        this.StopFrames();
        this.controller.OnFrame(now);
    }

    private void StopFrames()
    {
        if (this.frameRequested)
        {
            this.frameRequested = false;
            CompositionTarget.Rendering -= this.OnRendering;
        }
    }

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        // Scroll viewers inside pages raise it too, and it bubbles.
        if (!ReferenceEquals(e.OriginalSource, this.scrollViewer))
        {
            return;
        }

        // The scroll viewer reports a change once it has applied every queued one: it is where it is now.
        this.pendingScroll = null;
        this.controller.OnScrollChanged(e.ViewportHeightChange != 0 || e.ExtentHeightChange != 0);
    }

    private ulong WheelTimestamp(int timestamp)
    {
        if (!this.hasWheelTimestamp)
        {
            this.hasWheelTimestamp = true;
            this.wheelClock = (uint)timestamp;
        }
        else
        {
            // The difference of two wrapping timestamps is right across the wrap, as long as it is under 24 days.
            var elapsed = unchecked(timestamp - this.lastWheelTimestamp);
            if (elapsed > 0)
            {
                this.wheelClock += (ulong)elapsed;
            }
        }

        this.lastWheelTimestamp = timestamp;
        return this.wheelClock;
    }

    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        // Every wheel event comes here first: whatever was left to the page for an earlier one is over.
        this.DisarmWheelProbes();
        if (e.Delta == 0)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;
        var notches = e.Delta / 120.0;
        if (!this.NestedScrollerState(source, notches, out var nested, out var scroller, out var inPage, out var passedScrollable))
        {
            // In a popup, say: not the stack's.
            return;
        }

        if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) != 0)
        {
            // Ctrl zooms and Shift scrolls sideways, neither of which moves the stack. The stack's own scroll viewer
            // would still scroll vertically on Shift, so it is kept from it: here outside the pages, by
            // OnPanelMouseWheel inside them. Ctrl is left to whoever zooms, as on WinUI.
            if (!inPage && (Keyboard.Modifiers & ModifierKeys.Shift) != 0)
            {
                e.Handled = true;
            }

            return;
        }

        var direction = notches < 0 ? +1 : -1;
        if (this.scrollLimitIndicator.IsActive
            && (nested != NestedScroll.AtLimit || !ReferenceEquals(scroller, this.scrollLimitIndicator.Scroller) || direction != this.scrollLimitIndicator.Direction))
        {
            // Scrolling the other way, or somewhere else: the end is no longer what the user is pushing against.
            this.scrollLimitIndicator.Clear();
        }

        if (inPage && nested == NestedScroll.None && !passedScrollable)
        {
            // No scroll viewer with something to scroll is in the way, but a control in the page may use the wheel
            // itself, a spinner or a grid that scrolls its rows say: it gets the wheel first, and OnPanelMouseWheel
            // decides on the way up.
            this.ArmWheelProbes(source, e.Timestamp);
            return;
        }

        // WPF's scroll viewers mark the wheel handled even at their end, so one with something to scroll never passes
        // it on by itself: whether it or the stack gets the wheel is decided here, on the way down.
        var result = this.controller.OnWheel(notches, this.WheelTimestamp(e.Timestamp), nested);
        if (result == WheelResult.NotHandled)
        {
            return;
        }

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

    private void OnPanelMouseWheel(object sender, MouseWheelEventArgs e)
    {
        var deferred = this.deferredWheelTimestamp == e.Timestamp;
        var takenByScrollViewer = this.wheelTakenByScrollViewer;
        this.DisarmWheelProbes();
        if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) != 0)
        {
            // Nothing in the page used Shift and the wheel: the stack's own scroll viewer must not scroll on it either.
            if (!e.Handled && (Keyboard.Modifiers & ModifierKeys.Shift) != 0)
            {
                e.Handled = true;
            }

            return;
        }

        // Only what the preview left to the page is decided here. A control inside the page that used the wheel keeps
        // it, as on WinUI, but a scroll viewer with nothing to scroll that merely marked it handled does not count.
        if (!deferred || (e.Handled && !takenByScrollViewer))
        {
            return;
        }

        if (this.controller.OnWheel(e.Delta / 120.0, this.WheelTimestamp(e.Timestamp), NestedScroll.None) != WheelResult.NotHandled)
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Leaves the wheel event to the controls in the page under the pointer, and puts probes around each scroll viewer
    /// on its way up, because a scroll viewer marks the wheel handled even with nothing to scroll, which must not keep
    /// the stack from moving.
    /// </summary>
    /// <param name="source">Where the wheel comes from.</param>
    /// <param name="timestamp">The timestamp of the wheel event.</param>
    private void ArmWheelProbes(DependencyObject? source, int timestamp)
    {
        this.deferredWheelTimestamp = timestamp;

        // A scroll viewer that is itself the source has no element below it to probe: it is taken to get the wheel
        // unhandled, as only a handler of the preview could have used it first.
        this.handledBeforeScrollViewer = false;
        this.wheelTakenByScrollViewer = false;
        IInputElement? below = null;
        for (var current = source; current is not null && !ReferenceEquals(current, this.panel); current = ParentOf(current))
        {
            // An element's class handlers run before the handlers added to it, so a probe on the element below a
            // scroll viewer sees the wheel before the scroll viewer does, and one on the scroll viewer after.
            if (current is ScrollViewer scrollViewer)
            {
                if (below is not null)
                {
                    this.AddWheelProbe(below, this.OnWheelBeforeScrollViewer);
                }

                this.AddWheelProbe(scrollViewer, this.OnWheelAfterScrollViewer);
            }

            if (current is IInputElement element)
            {
                below = element;
            }
        }
    }

    private void AddWheelProbe(IInputElement element, MouseWheelEventHandler handler)
    {
        switch (element)
        {
            case UIElement uiElement:
                uiElement.AddHandler(MouseWheelEvent, handler, handledEventsToo: true);
                break;
            case ContentElement contentElement:
                contentElement.AddHandler(MouseWheelEvent, handler, handledEventsToo: true);
                break;
            case UIElement3D uiElement3D:
                uiElement3D.AddHandler(MouseWheelEvent, handler, handledEventsToo: true);
                break;
            default:
                return;
        }

        this.wheelProbes.Add((element, handler));
    }

    private void DisarmWheelProbes()
    {
        foreach (var (element, handler) in this.wheelProbes)
        {
            element.RemoveHandler(MouseWheelEvent, handler);
        }

        this.wheelProbes.Clear();
        this.deferredWheelTimestamp = null;
        this.handledBeforeScrollViewer = null;
        this.wheelTakenByScrollViewer = false;
    }

    private void OnWheelBeforeScrollViewer(object sender, MouseWheelEventArgs e) => this.handledBeforeScrollViewer = e.Handled;

    private void OnWheelAfterScrollViewer(object sender, MouseWheelEventArgs e)
    {
        if (this.handledBeforeScrollViewer == false && e.Handled)
        {
            this.wheelTakenByScrollViewer = true;
        }

        this.handledBeforeScrollViewer = null;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        var ctrl = (e.KeyboardDevice.Modifiers & ModifierKeys.Control) != 0;
        var ownsKeys = !this.ConsumesNavigationKeys(e.OriginalSource as DependencyObject);
        PageStackKey? key = e.Key switch
        {
            Key.PageDown when !IsMultilineTextBox(e.OriginalSource) => PageStackKey.PageDown,
            Key.PageUp when !IsMultilineTextBox(e.OriginalSource) => PageStackKey.PageUp,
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

    private void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        // Clicking empty page space should still give the stack keyboard focus for Page Up/Down.
        if (!this.IsKeyboardFocusWithin)
        {
            this.Focus();
        }
    }

    private void OnThumbDragStarted(object sender, DragStartedEventArgs e)
    {
        if (this.IsOwnScrollPart(e.OriginalSource as DependencyObject))
        {
            this.controller.OnThumbDragStarted();
        }
    }

    private void OnThumbDragCompleted(object sender, DragCompletedEventArgs e)
    {
        if (this.IsOwnScrollPart(e.OriginalSource as DependencyObject))
        {
            this.controller.OnThumbDragCompleted();
        }
    }

    private void OnManipulationStarted(object? sender, ManipulationStartedEventArgs e)
    {
        if (this.IsOwnScrollPart(e.OriginalSource as DependencyObject))
        {
            this.controller.OnGestureStarted();
        }
    }

    private void OnManipulationCompleted(object? sender, ManipulationCompletedEventArgs e)
    {
        // Raised once inertia has run out too, which is when the stack can come to rest.
        if (this.IsOwnScrollPart(e.OriginalSource as DependencyObject))
        {
            this.controller.OnGestureEnded();
        }
    }

    /// <summary>
    /// Steps through pages for the arrows and the track of the stack's own scrollbar, like the keyboard does, instead
    /// of letting the scroll viewer scroll by a line or a viewport.
    /// </summary>
    private void OnPreviewScrollBarCommand(object sender, ExecutedRoutedEventArgs e)
    {
        int direction;
        bool large;
        if (e.Command == ScrollBar.LineDownCommand)
        {
            (direction, large) = (+1, false);
        }
        else if (e.Command == ScrollBar.LineUpCommand)
        {
            (direction, large) = (-1, false);
        }
        else if (e.Command == ScrollBar.PageDownCommand)
        {
            (direction, large) = (+1, true);
        }
        else if (e.Command == ScrollBar.PageUpCommand)
        {
            (direction, large) = (-1, true);
        }
        else
        {
            return;
        }

        if (!this.IsOwnScrollPart(e.OriginalSource as DependencyObject))
        {
            return;
        }

        e.Handled = true;
        this.controller.OnScrollBarStep(direction, large);
    }

    private void OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs e)
    {
        // A scroll viewer inside a page handles the request for its own content first and then asks again for itself,
        // so only requests nothing inside the page has handled come here.
        if (e.TargetObject is not Visual target || !target.IsDescendantOf(this.panel))
        {
            return;
        }

        var index = this.panel.IndexOfContainerContaining(target);
        if (index < 0)
        {
            return;
        }

        var rect = e.TargetRect;
        if (rect.IsEmpty)
        {
            rect = new Rect(target is UIElement element ? element.RenderSize : default);
        }

        var bounds = target.TransformToAncestor(this.panel).TransformBounds(rect);
        if (this.controller.BringIntoView(index, bounds.Top, bounds.Bottom))
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Gets a value indicating whether <paramref name="source"/> is a scroll bar, thumb or presenter of this stack's own
    /// scroll viewer, or the scroll viewer itself, rather than part of a page.
    /// </summary>
    private bool IsOwnScrollPart(DependencyObject? source)
    {
        for (var current = source; current is not null; current = ParentOf(current))
        {
            if (ReferenceEquals(current, this.panel))
            {
                return false;
            }

            if (ReferenceEquals(current, this.scrollViewer))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Tells what a scroll viewer inside a page, under the pointer, makes of the wheel: the innermost one with
    /// something to scroll in that direction gets it; one at its end that does not chain stops it; otherwise the stack
    /// does.
    /// </summary>
    /// <param name="source">Where the wheel comes from.</param>
    /// <param name="notches">The notches, positive scrolling up.</param>
    /// <param name="state">What the scroll viewers inside the page make of the wheel.</param>
    /// <param name="scroller">The scroll viewer that gets or stops the wheel, if any.</param>
    /// <param name="inPage">Whether <paramref name="source"/> is in a page.</param>
    /// <param name="passedScrollable">
    /// Whether a scroll viewer with something to scroll is between <paramref name="source"/> and the stack. A scroll
    /// viewer marks the wheel handled even at its end, so one has to be judged on the way down; one with nothing to
    /// scroll, the one inside every text box say, does not use the wheel.
    /// </param>
    /// <returns><c>false</c> if <paramref name="source"/> is not inside the stack's scroll viewer, in a popup say.</returns>
    private bool NestedScrollerState(DependencyObject? source, double notches, out NestedScroll state, out ScrollViewer? scroller, out bool inPage, out bool passedScrollable)
    {
        state = NestedScroll.None;
        scroller = null;
        inPage = false;
        passedScrollable = false;
        for (var current = source; current is not null; current = WheelParentOf(current))
        {
            if (ReferenceEquals(current, this.scrollViewer))
            {
                return true;
            }

            if (ReferenceEquals(current, this.panel))
            {
                inPage = true;
                continue;
            }

            if (current is not ScrollViewer nested)
            {
                continue;
            }

            passedScrollable |= nested.ScrollableHeight > PageSnapGeometry.Epsilon;
            if (state != NestedScroll.None)
            {
                continue;
            }

            var chains = this.IsNestedScrollChainingEnabled && GetIsScrollChainingEnabled(nested);
            var nestedState = PageStackController.EvaluateNestedScroller(nested.VerticalOffset, nested.ExtentHeight, nested.ViewportHeight, notches, chains);
            if (nestedState != NestedScroll.None)
            {
                state = nestedState;
                scroller = nested;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets a value indicating whether the focused element uses arrow keys, Home and End itself.
    /// </summary>
    private bool ConsumesNavigationKeys(DependencyObject? source)
    {
        for (var current = source; current is not null && !ReferenceEquals(current, this); current = ParentOf(current))
        {
            if (current is TextBoxBase or PasswordBox or RangeBase or Selector or TreeView or DatePicker or Calendar or MenuBase)
            {
                return true;
            }
        }

        return false;
    }
}
