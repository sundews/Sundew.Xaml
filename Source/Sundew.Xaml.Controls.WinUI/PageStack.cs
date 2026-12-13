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
using System.Diagnostics;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;

/// <summary>
/// A snapping page stack: a vertical stack of pages that scrolls smoothly and always comes to rest on a page.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Mouse wheel notches, Page Up/Down, arrow keys and focus changes animate to the next resting position.</item>
/// <item>A touchpad that sends wheel events, as it does on Uno, moves one page a swipe; inside a page taller than the
/// viewport it scrolls freely. On WinUI a precision touchpad pans the scroll viewer like touch instead.</item>
/// <item>Dragging the scrollbar, or panning by touch or, on WinUI, with a precision touchpad, scrolls freely, inertia
/// included, and comes to rest on the nearest page when released.</item>
/// <item>Only pages within <see cref="RealizationRadius"/> of the active page, and pages in the viewport, have live controls;
/// with <see cref="KeepPagesRealized"/> on, pages keep their controls once they have them.</item>
/// <item>A scroll viewer inside a page gets the wheel first; at its end it passes the wheel on to the stack, or, when
/// <see cref="IsNestedScrollChainingEnabled"/> is off, keeps it and shows <see cref="ScrollLimitFeedback"/>. A pan
/// is passed on by the scroll viewer itself, whatever the stack says, see <see cref="IsNestedScrollChainingEnabled"/>.</item>
/// </list>
/// <para>
/// The stack's <see cref="Control.Background"/> is drawn behind its pages.
/// </para>
/// <para>
/// A page is shown by a <see cref="ContentControl"/> with <see cref="ItemTemplate"/> as its template. WinUI has no data
/// templates chosen by type, so without a template an item that is a <see cref="UIElement"/> is shown as it is and any
/// other item as its text.
/// </para>
/// <para>
/// WinUI has no default binding modes: bind <see cref="ActiveIndex"/> with Mode=TwoWay to follow the stack, because the
/// stack sets the property as it scrolls, which replaces a one way binding.
/// </para>
/// </remarks>
public partial class PageStack : Control, IPageStackHost
{
    /// <summary>
    /// Identifies the <see cref="ItemsSource"/> property.
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(object), typeof(PageStack), new PropertyMetadata(null, OnPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="ItemTemplate"/> property.
    /// </summary>
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(
        nameof(ItemTemplate), typeof(DataTemplate), typeof(PageStack), new PropertyMetadata(null, OnPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="ActiveIndex"/> property.
    /// </summary>
    public static readonly DependencyProperty ActiveIndexProperty = DependencyProperty.Register(
        nameof(ActiveIndex), typeof(int), typeof(PageStack), new PropertyMetadata(0, OnPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="RealizationRadius"/> property.
    /// </summary>
    public static readonly DependencyProperty RealizationRadiusProperty = DependencyProperty.Register(
        nameof(RealizationRadius), typeof(int), typeof(PageStack), new PropertyMetadata(2, OnPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="KeepPagesRealized"/> property.
    /// </summary>
    public static readonly DependencyProperty KeepPagesRealizedProperty = DependencyProperty.Register(
        nameof(KeepPagesRealized), typeof(bool), typeof(PageStack), new PropertyMetadata(false, OnPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="Spacing"/> property.
    /// </summary>
    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
        nameof(Spacing), typeof(double), typeof(PageStack), new PropertyMetadata(24d, OnPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="Padding"/> property.
    /// </summary>
    /// <remarks>
    /// This deliberately hides the Padding of <see cref="Control"/>, whose default of none cannot be changed: a stack
    /// has padding around its pages unless told otherwise, and the top padding is also the gap above a snapped page.
    /// </remarks>
    public static new readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding), typeof(Thickness), typeof(PageStack), new PropertyMetadata(new Thickness(24), OnPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="MaxPageWidth"/> property.
    /// </summary>
    public static readonly DependencyProperty MaxPageWidthProperty = DependencyProperty.Register(
        nameof(MaxPageWidth), typeof(double), typeof(PageStack), new PropertyMetadata(960d, OnPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="FillViewport"/> property.
    /// </summary>
    public static readonly DependencyProperty FillViewportProperty = DependencyProperty.Register(
        nameof(FillViewport), typeof(bool), typeof(PageStack), new PropertyMetadata(false, OnPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="IsNestedScrollChainingEnabled"/> property.
    /// </summary>
    public static readonly DependencyProperty IsNestedScrollChainingEnabledProperty = DependencyProperty.Register(
        nameof(IsNestedScrollChainingEnabled), typeof(bool), typeof(PageStack), new PropertyMetadata(true));

    /// <summary>
    /// Identifies the <see cref="ScrollLimitFeedback"/> property.
    /// </summary>
    public static readonly DependencyProperty ScrollLimitFeedbackProperty = DependencyProperty.Register(
        nameof(ScrollLimitFeedback), typeof(ScrollLimitFeedback), typeof(PageStack), new PropertyMetadata(global::Sundew.Xaml.Controls.ScrollLimitFeedback.Scrollbar, OnPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="ScrollLimitColor"/> property.
    /// </summary>
    public static readonly DependencyProperty ScrollLimitColorProperty = DependencyProperty.Register(
        nameof(ScrollLimitColor), typeof(Color?), typeof(PageStack), new PropertyMetadata(null));

    /// <summary>
    /// Identifies the <see cref="IsAnimationEnabled"/> property.
    /// </summary>
    public static readonly DependencyProperty IsAnimationEnabledProperty = DependencyProperty.Register(
        nameof(IsAnimationEnabled), typeof(bool), typeof(PageStack), new PropertyMetadata(true));

    /// <summary>
    /// Identifies the IsScrollChainingEnabled attached property, which a scroll viewer inside a page sets to false to
    /// keep the wheel to itself at its ends, whatever <see cref="IsNestedScrollChainingEnabled"/> says.
    /// </summary>
    /// <remarks>
    /// It may be set on the scroll viewer or on the control whose template holds it, a ListView, a GridView or a
    /// TreeView say; false on any element between the scroll viewer and the next scroll viewer out, or the stack, counts.
    /// WinUI's own <see cref="ScrollViewer.IsVerticalScrollChainingEnabled"/> is honored too, but it also stops touch
    /// panning, and on WinUI precision touchpad panning, from chaining on to the stack; this one is about the wheel only.
    /// </remarks>
    public static readonly DependencyProperty IsScrollChainingEnabledProperty = DependencyProperty.RegisterAttached(
        "IsScrollChainingEnabled", typeof(bool), typeof(PageStack), new PropertyMetadata(true));

    /// <summary>
    /// The name of the panel at the root of the stack's template, which holds its scroll viewer and the overlay.
    /// </summary>
    private const string RootName = "PageStackRoot";
#if !SUNDEW_WINUI

    // The scroll viewers inside pages that keep a wheel they cannot use from the scroll viewers around them, see
    // OnLimitScrollerWheel. Weak, and the handler static, so that neither keeps a page or a stack alive.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ScrollViewer, object> LimitScrollers = new();
    private static readonly PointerEventHandler LimitScrollerWheelHandler = OnLimitScrollerWheel;
#endif

    private readonly ScrollViewer scrollViewer;
    private readonly PageStackPanel panel;
    private readonly ScrollLimitIndicator scrollLimitIndicator;
    private readonly DispatcherTimer settleTimer;
    private readonly PageStackController controller;
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly List<Thumb> hookedThumbs = new();
#if !SUNDEW_WINUI

    // Uno raises no direct manipulation events, so a touch pan is recognized by what it does.
    private readonly UnoPanTracker pan = new();
#endif

    // The offsets asked of the scroll viewer that it has not applied yet. ChangeView is applied asynchronously, so
    // until the scroll viewer reports an offset, the stack is where it was last asked to be.
    private readonly ScrollRequestLedger requests = new();
    private ScrollBar? verticalScrollBar;
    private INotifyCollectionChanged? observedCollection;
    private bool isObservingCollection;
    private bool updatingActiveIndex;
    private bool isLoaded;
    private bool frameRequested;
    private TimeSpan lastFrameTime = TimeSpan.MinValue;

    // Scroll viewer events raised from inside ChangeView, where an offset is applied synchronously.
    private bool isApplyingOffset;
    private bool viewChangedWhileApplying;

    // The viewport and extent last told to the controller, to tell it when they changed.
    private double reportedViewportHeight = double.NaN;
    private double reportedExtentHeight = double.NaN;
    private bool scrollMetricsChanged;
    private bool scrollMetricsPosted;
    private bool isThumbDragging;

    // The height the stack was measured with: the viewport height for this layout pass, before the scroll viewer knows it.
    private double measureHeight = double.NaN;

    /// <summary>
    /// Initializes a new instance of the <see cref="PageStack"/> class.
    /// </summary>
    public PageStack()
    {
        this.controller = new PageStackController(this);
        this.panel = new PageStackPanel(this);

        // The stack's own scroll viewer is only ever moved by the stack, by its scrollbar and by touch: the wheel and
        // the keys are handled before they reach it, and it neither snaps nor chains on to a scroll viewer outside.
        this.scrollViewer = new ScrollViewer
        {
            Content = this.panel,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollMode = ScrollMode.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollMode = ScrollMode.Enabled,
            ZoomMode = ZoomMode.Disabled,
            VerticalSnapPointsType = SnapPointsType.None,
            IsVerticalScrollChainingEnabled = false,
            IsHorizontalScrollChainingEnabled = false,
            IsTabStop = false,
        };
        this.scrollLimitIndicator = new ScrollLimitIndicator(this);

        this.scrollViewer.ViewChanged += this.OnViewChanged;
        this.scrollViewer.RegisterPropertyChangedCallback(ScrollViewer.ExtentHeightProperty, this.OnScrollMetricsChanged);
        this.scrollViewer.RegisterPropertyChangedCallback(ScrollViewer.ViewportHeightProperty, this.OnScrollMetricsChanged);
        this.scrollViewer.RegisterPropertyChangedCallback(ScrollViewer.ScrollableHeightProperty, this.OnScrollMetricsChanged);
#if SUNDEW_WINUI
        this.scrollViewer.DirectManipulationStarted += this.OnDirectManipulationStarted;
        this.scrollViewer.DirectManipulationCompleted += this.OnDirectManipulationCompleted;
#endif

        // WinUI has no tunneling wheel event. A handler on the panel, inside the stack's scroll viewer, runs after any
        // scroll viewer inside a page under the pointer and before the stack's own scroll viewer, so it can decide
        // which of them the wheel is for and keep the stack's own from scrolling natively.
        this.panel.AddHandler(PointerWheelChangedEvent, new PointerEventHandler(this.OnPointerWheelChanged), true);
        this.panel.AddHandler(KeyDownEvent, new KeyEventHandler(OnPanelKeyDown), false);
        this.panel.AddHandler(BringIntoViewRequestedEvent, new TypedEventHandler<UIElement, BringIntoViewRequestedEventArgs>(this.OnBringIntoViewRequested), true);
        this.PreviewKeyDown += this.OnPreviewKeyDown;
        this.AddHandler(PointerPressedEvent, new PointerEventHandler(this.OnPointerPressed), true);
#if !SUNDEW_WINUI

        // Handled ones too, as the scroll viewer marks a touch contact's events handled.
        this.AddHandler(PointerReleasedEvent, new PointerEventHandler(this.OnPointerReleased), true);
        this.AddHandler(PointerCanceledEvent, new PointerEventHandler(this.OnPointerCanceled), true);
        this.panel.AddHandler(PointerMovedEvent, new PointerEventHandler(this.OnPanelPointerMoved), true);
#endif
        this.Loaded += this.OnLoaded;
        this.Unloaded += this.OnUnloaded;

        this.settleTimer = new DispatcherTimer { Interval = PageStackController.SettleDelay };
        this.settleTimer.Tick += this.OnSettleTimerTick;

        this.IsTabStop = true;
        this.Template = CreateTemplate();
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
    /// Raised when the wheel pushes against the end of a scroll viewer inside a page that does not pass it on. Not
    /// raised for a touch pan, or on WinUI a precision touchpad pan, see <see cref="IsNestedScrollChainingEnabled"/>.
    /// </summary>
    public event EventHandler<ScrollLimitReachedEventArgs>? ScrollLimitReached;

    /// <summary>
    /// Gets or sets the pages. Each item is shown through <see cref="ItemTemplate"/>.
    /// </summary>
    public IEnumerable? ItemsSource
    {
        get => this.GetValue(ItemsSourceProperty) as IEnumerable;
        set => this.SetValue(ItemsSourceProperty, value);
    }

    /// <summary>
    /// Gets or sets the template for a page; when null, a page that is a <see cref="UIElement"/> is shown as it is and
    /// any other page as its text.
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
    /// Gets or sets how many pages before and after the active page have controls. It cannot be negative, and any
    /// value up to <see cref="int.MaxValue"/> works: one at least as large as the number of pages realizes every page.
    /// </summary>
    public int RealizationRadius
    {
        get
        {
            return (int)this.GetValue(RealizationRadiusProperty);
        }

        set
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "The realization radius cannot be negative.");
            }

            this.SetValue(RealizationRadiusProperty, value);
        }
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
        get
        {
            return (bool)this.GetValue(KeepPagesRealizedProperty);
        }

        set
        {
            this.SetValue(KeepPagesRealizedProperty, value);
        }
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
    /// Gets or sets the space around the stack. The top padding is also the gap above a snapped page.
    /// </summary>
    public new Thickness Padding
    {
        get => (Thickness)this.GetValue(PaddingProperty);
        set => this.SetValue(PaddingProperty, value);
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
    /// Gets or sets a value indicating whether the wheel over a scrollable area inside a page, a list or a chat say,
    /// moves on to the next or previous page once that area has reached its end. When false, the wheel over such an
    /// area only ever scrolls the area, and <see cref="ScrollLimitFeedback"/> shows why nothing moves at its end; pages
    /// change by scrolling elsewhere on the page, with the keyboard or the scrollbar. An area whose content fits has
    /// nothing to scroll and does not count. A scroll viewer inside a page, or a list around one, can also opt out on
    /// its own with the IsScrollChainingEnabled attached property, see <see cref="SetIsScrollChainingEnabled"/>, or
    /// with <see cref="ScrollViewer.IsVerticalScrollChainingEnabled"/>.
    /// </summary>
    /// <remarks>
    /// This is about the mouse wheel, and about a touchpad where it sends wheel events, as on Uno. Touch pans, and on
    /// WinUI precision touchpad pans too, are carried out by the scroll viewers themselves: one at its end passes the
    /// pan on to the stack whatever this says, and the stack then scrolls freely and comes to rest on the nearest page,
    /// with no <see cref="ScrollLimitFeedback"/> and no <see cref="ScrollLimitReached"/>. Set
    /// <see cref="ScrollViewer.IsVerticalScrollChainingEnabled"/> to false on that scroll viewer to keep pans in it too.
    /// </remarks>
    public bool IsNestedScrollChainingEnabled
    {
        get => (bool)this.GetValue(IsNestedScrollChainingEnabledProperty);
        set => this.SetValue(IsNestedScrollChainingEnabledProperty, value);
    }

    /// <summary>
    /// Gets or sets the feedback shown on a scroll viewer inside a page when the wheel pushes against its end and it
    /// does not pass the wheel on. A touch pan, or on WinUI a precision touchpad pan, never shows it, see
    /// <see cref="IsNestedScrollChainingEnabled"/>.
    /// </summary>
    public ScrollLimitFeedback ScrollLimitFeedback
    {
        get => (ScrollLimitFeedback)this.GetValue(ScrollLimitFeedbackProperty);
        set => this.SetValue(ScrollLimitFeedbackProperty, value);
    }

    /// <summary>
    /// Gets or sets the color of the scroll limit glow; when null, the system accent color.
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
    /// Gets the scroll offset of the stack. The scroll viewer applies a change asynchronously, so this is the offset
    /// it was last asked to scroll to until it reports having got there.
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
    int IPageStackHost.RealizationRadius => Math.Max(0, this.RealizationRadius);

    /// <inheritdoc/>
    double IPageStackHost.CurrentOffset => this.CurrentOffset;

    /// <inheritdoc/>
    bool IPageStackHost.CanAnimate => this.IsAnimationEnabled && this.isLoaded;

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

            return this.scrollViewer.ViewportHeight > 0 ? this.scrollViewer.ViewportHeight : this.ActualHeight;
        }
    }

    /// <summary>
    /// Gets the offset the scroll viewer is at, or will be at once it has applied what it was asked to do. Reporting
    /// the offset it is still at while a change is outstanding would make the controller take its own scrolling for
    /// the user's.
    /// </summary>
    private double CurrentOffset => this.requests.Current(this.scrollViewer.VerticalOffset, this.clock.Elapsed);

    /// <summary>
    /// Gets a value indicating whether a scroll viewer inside a page passes the wheel on to the stack at its ends.
    /// </summary>
    /// <param name="element">The scroll viewer, or the control whose template holds it.</param>
    /// <returns><c>false</c> if it keeps the wheel to itself.</returns>
    public static bool GetIsScrollChainingEnabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsScrollChainingEnabledProperty);
    }

    /// <summary>
    /// Sets a value indicating whether a scroll viewer inside a page passes the wheel on to the stack at its ends.
    /// </summary>
    /// <param name="element">The scroll viewer, or the control whose template holds it, a ListView say.</param>
    /// <param name="value"><c>false</c> to keep the wheel to itself.</param>
    public static void SetIsScrollChainingEnabled(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsScrollChainingEnabledProperty, value);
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
        // Clamped as ChangeView clamps, against what the scroll viewer knows now. That may be less than asked for
        // when its extent has not caught up with a layout change; the controller then asks again once it has.
        var target = Math.Max(0, Math.Min(offset, Math.Max(0, this.scrollViewer.ScrollableHeight)));
        var current = this.CurrentOffset;
        if (Math.Abs(target - current) < 0.001)
        {
            return this.RememberOffset();
        }

        if (!this.isLoaded)
        {
            // Out of the tree, where the scroll viewer may drop a request and reports nothing: the stack is there from
            // now on, and asks again once it is shown. Finishing an animation on detaching, or a gesture cut short by
            // it, ends on a page this way rather than wherever the scroll viewer was left.
            this.requests.Promise(target, this.clock.Elapsed);
            return this.RememberOffset();
        }

        var before = this.scrollViewer.VerticalOffset;
        bool accepted;
        this.isApplyingOffset = true;
        this.viewChangedWhileApplying = false;
        try
        {
            accepted = this.scrollViewer.ChangeView(null, target, null, true);
        }
        finally
        {
            this.isApplyingOffset = false;
        }

        var after = this.scrollViewer.VerticalOffset;
        var appliedNow = this.viewChangedWhileApplying || Math.Abs(after - before) > 0.001;
        this.requests.Request(target, before, after, accepted, appliedNow, this.clock.Elapsed);
        if (this.viewChangedWhileApplying)
        {
            // Swallowed above, because the controller is in the middle of applying an offset and only learns what it
            // is from the value returned. Told afterwards, as OnViewChanged would have, so that pages in view are
            // realized and a request still outstanding by then is matched against where the scroll viewer is.
            this.viewChangedWhileApplying = false;
            this.DispatcherQueue.TryEnqueue(() =>
            {
                this.ReconcileOutstandingOffsets();
                this.NotifyScrollChanged(viewChanged: true);
            });
        }

        return this.RememberOffset();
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
        if (!this.isLoaded)
        {
            return false;
        }

        // One shot: subscribed to only while a frame is wanted, so that an idle stack costs nothing per frame.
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
            this.SetValue(ActiveIndexProperty, index);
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

        return base.MeasureOverride(availableSize);
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // The scroll viewer and the overlay outlive a template: moved into the panel at the root of the new one, the
        // overlay last, so that it is drawn over the pages and the scrollbar.
        var root = this.GetTemplateChild(RootName) as Panel;
        if (root is null && VisualTreeHelper.GetChildrenCount(this) > 0)
        {
            root = VisualTreeHelper.GetChild(this, 0) as Panel;
        }

        foreach (var child in new UIElement[] { this.scrollViewer, this.scrollLimitIndicator })
        {
            if (VisualTreeHelper.GetParent(child) is Panel previous && !ReferenceEquals(previous, root))
            {
                previous.Children.Remove(child);
            }

            if (root is not null && !root.Children.Contains(child))
            {
                root.Children.Add(child);
            }
        }
    }

    /// <summary>
    /// Makes the stack's template: a panel the stack fills itself, transparent so that a click anywhere on the stack
    /// reaches it and focuses it, holding first a border that draws the stack's background behind the pages.
    /// </summary>
    /// <remarks>
    /// A control shows nothing but its template in WinUI, and a template is made from markup only. Uno's template
    /// from a factory is internal to Uno, so it reads markup too. The background is not the panel's own, because a
    /// control has none by default, and a panel without one is not hit tested.
    /// </remarks>
    private static ControlTemplate CreateTemplate() =>
        (ControlTemplate)Microsoft.UI.Xaml.Markup.XamlReader.Load(
            "<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
            + "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">"
            + "<Grid x:Name=\"" + RootName + "\" Background=\"Transparent\">"
            + "<Border Background=\"{TemplateBinding Background}\"/>"
            + "</Grid>"
            + "</ControlTemplate>");

    private static void OnPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((PageStack)d).OnPropertyChanged(e);

    private static bool IsUsableHeight(double height) => !double.IsNaN(height) && !double.IsInfinity(height) && height > 0;

    private static bool SameHeight(double a, double b) =>
        (double.IsNaN(a) && double.IsNaN(b)) || Math.Abs(a - b) <= 0.01;

    private static bool IsMultilineTextBox(object? source) => source is TextBox { AcceptsReturn: true } or RichEditBox;

    private static bool IsControlDown() =>
        InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(CoreVirtualKeyStates.Down);

    /// <summary>
    /// Keeps navigation keys that nothing inside a page used from the stack's own scroll viewer, which would scroll
    /// natively and fight the snapping.
    /// </summary>
    private static void OnPanelKeyDown(object sender, KeyRoutedEventArgs e)
    {
        switch (e.Key)
        {
            case VirtualKey.PageDown:
            case VirtualKey.PageUp:
            case VirtualKey.Down:
            case VirtualKey.Up:
            case VirtualKey.Home:
            case VirtualKey.End:
                e.Handled = true;
                break;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the focused element uses arrow keys, Home and End itself.
    /// </summary>
    private static bool ConsumesNavigationKeys(object? source, DependencyObject stack)
    {
        for (var current = source as DependencyObject; current is not null && !ReferenceEquals(current, stack); current = VisualTreeHelper.GetParent(current))
        {
            if (current is TextBox or PasswordBox or RichEditBox or AutoSuggestBox or NumberBox or RangeBase or Selector or TreeView
                or CalendarDatePicker or CalendarView or DatePicker or TimePicker)
            {
                return true;
            }
        }

        return false;
    }

    private static bool SameItems(IReadOnlyList<object?> a, IReadOnlyList<object?> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (!ReferenceEquals(a[i], b[i]))
            {
                return false;
            }
        }

        return true;
    }
#if !SUNDEW_WINUI

    /// <summary>
    /// Keeps a wheel that a scroll viewer inside a page cannot use, at its end, from the scroll viewers around it when
    /// it does not chain. Uno's scroll viewer leaves such a wheel unhandled for the one around it to scroll, and the
    /// stack hears of the wheel only after that: marked handled here, on its way out of the inner one, nothing moves,
    /// as on the other platforms, and the stack shows why. Static, and the stack found from the scroll viewer, so that
    /// a scroll viewer that leaves the stack neither keeps it alive nor acts for it.
    /// </summary>
    private static void OnLimitScrollerWheel(object sender, PointerRoutedEventArgs e)
    {
        if (e.Handled
            || sender is not ScrollViewer { VerticalScrollMode: not ScrollMode.Disabled } scroller
            || (e.KeyModifiers & (VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift)) != 0
            || FindOwningStack(scroller) is not { } stack)
        {
            return;
        }

        var properties = e.GetCurrentPoint(scroller).Properties;
        if (properties.IsHorizontalMouseWheel || properties.MouseWheelDelta == 0)
        {
            return;
        }

        if (stack.EvaluateNestedScroller(scroller, properties.MouseWheelDelta / 120.0) == NestedScroll.AtLimit)
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Finds the stack a scroll viewer is inside a page of: the nearest one whose panel is around it.
    /// </summary>
    private static PageStack? FindOwningStack(DependencyObject element)
    {
        PageStackPanel? panel = null;
        for (var current = VisualTreeHelper.GetParent(element); current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is PageStackPanel pagePanel)
            {
                panel = pagePanel;
            }
            else if (current is PageStack stack)
            {
                if (ReferenceEquals(stack.panel, panel))
                {
                    return stack;
                }

                // The scroll viewer of a stack inside a page of another.
                panel = null;
            }
        }

        return null;
    }
#endif

    private void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == ItemsSourceProperty)
        {
            this.ObserveCollection(e.NewValue as IEnumerable);
            this.controller.ResetItems(this.Snapshot());
        }
        else if (e.Property == ActiveIndexProperty)
        {
            if (!this.updatingActiveIndex)
            {
                this.controller.OnActiveIndexSet((int)e.NewValue);
            }
        }
        else if (e.Property == ItemTemplateProperty || e.Property == FillViewportProperty)
        {
            this.panel.UnrealizeAll();
            this.panel.InvalidateMeasure();
            this.controller.UpdateRealization();
        }
        else if (e.Property == RealizationRadiusProperty)
        {
            if ((int)e.NewValue < 0)
            {
                // WinUI has no validation of property values, and an exception thrown here would cross into the
                // framework's native code: a negative radius set by a binding or by markup is taken as none.
                this.SetValue(RealizationRadiusProperty, 0);
                return;
            }

            this.controller.UpdateRealization();
        }
        else if (e.Property == KeepPagesRealizedProperty)
        {
            this.controller.UpdateRealization();
        }
        else if (e.Property == SpacingProperty
            || e.Property == PaddingProperty
            || e.Property == MaxPageWidthProperty)
        {
            this.panel.InvalidateMeasure();
        }
        else if (e.Property == ScrollLimitFeedbackProperty && (ScrollLimitFeedback)e.NewValue == ScrollLimitFeedback.None)
        {
            this.scrollLimitIndicator.Clear();
        }
    }

    private IReadOnlyList<object?> Snapshot() =>
        this.ItemsSource is null ? Array.Empty<object?>() : this.ItemsSource.Cast<object?>().ToList();

    /// <summary>
    /// Follows changes to the pages. Only while the stack is in the tree: a collection that outlives the view, in a view
    /// model kept across navigation say, would otherwise keep the stack, its pages and their controls alive.
    /// </summary>
    private void ObserveCollection(IEnumerable? source)
    {
        this.StopObservingCollection();
        this.observedCollection = source as INotifyCollectionChanged;
        if (this.isLoaded)
        {
            this.StartObservingCollection();
        }
    }

    private void StartObservingCollection()
    {
        if (this.isObservingCollection || this.observedCollection is null)
        {
            return;
        }

        this.observedCollection.CollectionChanged += this.OnSourceCollectionChanged;
        this.isObservingCollection = true;

        // Catch up on changes made while out of the tree. Not knowing what they were, the controller matches the pages
        // by identity, which keeps the page in view and the controls of pages still there.
        var items = this.Snapshot();
        if (!SameItems(items, this.controller.Items))
        {
            this.controller.ChangeItems(items, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }

    private void StopObservingCollection()
    {
        if (this.isObservingCollection && this.observedCollection is not null)
        {
            this.observedCollection.CollectionChanged -= this.OnSourceCollectionChanged;
        }

        this.isObservingCollection = false;
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        this.controller.ChangeItems(this.Snapshot(), e);

    private void OnSettleTimerTick(object? sender, object e)
    {
        this.settleTimer.Stop();
#if !SUNDEW_WINUI
        if (this.pan.IsPanning)
        {
            // No change for the settle delay while panning: the pan is over, whether or not the scroll viewer said so,
            // unless a finger rests on the stack, which is still panning it.
            if (this.pan.TryEndOnSettle(this.clock.Elapsed))
            {
                this.controller.OnGestureEnded();
            }
            else
            {
                this.settleTimer.Start();
            }

            return;
        }
#endif

        this.controller.OnSettleTimerElapsed();
    }

    private void OnRendering(object? sender, object e)
    {
        // The time of the frame being drawn. Rendering may be raised more than once for one frame, with the same time:
        // the animation waits for the next one rather than advancing twice to the same place.
        var now = e is RenderingEventArgs rendering ? rendering.RenderingTime : this.clock.Elapsed;
        if (now <= this.lastFrameTime)
        {
            return;
        }

        this.lastFrameTime = now;
        CompositionTarget.Rendering -= this.OnRendering;
        this.frameRequested = false;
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

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        this.isLoaded = true;
        this.HookScrollBar();
        this.StartObservingCollection();
        if (this.requests.Resume(this.clock.Elapsed) is { } latest)
        {
            // Asked for while out of the tree, where the scroll viewer may have dropped it, and waited for from now,
            // however long the stack was away: the settling below must find the stack where it was promised to be.
            this.scrollViewer.ChangeView(null, latest, null, true);
        }

        // Unloaded while between pages, by free scrolling: come to rest once laid out again.
        this.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, this.controller.SettleNow);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (this.IsLoaded)
        {
            // WinUI raises Unloaded after Loaded when an element is moved within the tree: it is still shown.
            return;
        }

        this.isLoaded = false;
        this.requests.Suspend();
        this.StopFrames();
        this.scrollLimitIndicator.Clear();
        this.StopObservingCollection();

        // A scroll viewer taken out of the tree need not finish a thumb drag or a pan, which would leave the stack free
        // scrolling, and never settling, for good. Ended here instead: unable to animate now, each comes to rest on a
        // page at once.
        if (this.isThumbDragging)
        {
            this.isThumbDragging = false;
            this.controller.OnThumbDragCompleted();
        }

#if !SUNDEW_WINUI
        this.pan.Reset();
#endif
        if (this.controller.IsFreeScrolling)
        {
            this.controller.OnGestureEnded();
        }

        this.controller.OnDetached();
    }

    /// <summary>
    /// The scroll viewer moved, by itself or because it was asked to.
    /// </summary>
    private void OnViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        if (this.isApplyingOffset)
        {
            this.viewChangedWhileApplying = true;
            return;
        }

#if SUNDEW_WINUI
        this.ReconcileOutstandingOffsets();
        this.NotifyScrollChanged(viewChanged: true);
#else
        var foreign = this.ReconcileOutstandingOffsets();
        var now = this.clock.Elapsed;

        // Uno raises no direct manipulation events, so a touch pan is recognized by what it does: intermediate views
        // the stack did not ask for, outside a thumb drag and the scroll viewer's own animation of a scrollbar click,
        // start one, and the final view ends it. The settle timer ends one that never reports a final view.
        if (this.pan.TryStart(e.IsIntermediate, foreign, this.isThumbDragging, now))
        {
            this.ForgetRequests();
            this.controller.OnGestureStarted();
        }

        this.NotifyScrollChanged(viewChanged: true);
        if (this.pan.TryEndOnView(e.IsIntermediate, now))
        {
            this.controller.OnGestureEnded();
        }
#endif
    }

    /// <summary>
    /// The extent, the viewport or the scrollable height changed. Told to the controller after the layout pass that
    /// changed them, as a scroll changed event would be, once for all three: the controller applies an offset it could
    /// not apply before the extent caught up.
    /// </summary>
    private void OnScrollMetricsChanged(DependencyObject sender, DependencyProperty property)
    {
        if (this.scrollMetricsPosted)
        {
            return;
        }

        this.scrollMetricsPosted = true;
        this.DispatcherQueue.TryEnqueue(() =>
        {
            this.scrollMetricsPosted = false;
            this.NotifyScrollChanged(viewChanged: false);
        });
    }

    /// <summary>
    /// Tells the controller that the scroll viewer changed.
    /// </summary>
    /// <param name="viewChanged">Whether the offset changed, rather than only the viewport or the extent.</param>
    private void NotifyScrollChanged(bool viewChanged)
    {
        var viewport = this.scrollViewer.ViewportHeight;
        var extent = this.scrollViewer.ExtentHeight;
        if (!SameHeight(viewport, this.reportedViewportHeight) || !SameHeight(extent, this.reportedExtentHeight))
        {
            this.scrollMetricsChanged = true;
        }

        this.reportedViewportHeight = viewport;
        this.reportedExtentHeight = extent;

        // Kept until the next view change: a scroll viewer that clamps its offset to a smaller extent reports the
        // clamped offset separately, after the extent, and that change is the layout's doing, not the user's.
        var changed = this.scrollMetricsChanged;
        if (viewChanged)
        {
            this.scrollMetricsChanged = false;
        }

        this.controller.OnScrollChanged(changed);
        this.RememberOffset();
    }

    /// <summary>
    /// Matches the offset the scroll viewer reports against the offsets it was asked for, see
    /// <see cref="ScrollRequestLedger.Reconcile"/>.
    /// </summary>
    /// <returns><c>true</c> if the scroll viewer is somewhere the stack did not ask for.</returns>
    private bool ReconcileOutstandingOffsets() =>
        this.requests.Reconcile(this.scrollViewer.VerticalOffset, this.scrollViewer.ScrollableHeight, this.clock.Elapsed);

    /// <summary>
    /// Remembers the offset the controller now knows the stack to be at, to recognize a late report of it.
    /// </summary>
    /// <returns>The offset.</returns>
    private double RememberOffset() => this.requests.Remember(this.scrollViewer.VerticalOffset, this.clock.Elapsed);

    /// <summary>
    /// Forgets what the scroll viewer was asked to do: the user has taken over, and the offset it reports is the one.
    /// </summary>
    private void ForgetRequests() => this.requests.Forget();

    private void OnPointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
#if !SUNDEW_WINUI

        // For the wheel events to come, should the pointer not have moved over this scroll viewer before.
        this.HookLimitScrollers(e.OriginalSource);
#endif
        var point = e.GetCurrentPoint(this);
        var properties = point.Properties;
        if (properties.IsHorizontalMouseWheel || properties.MouseWheelDelta == 0)
        {
            return;
        }

        // Handled on the way up from inside a page. The wheel over the stack's own scrollbar does not come from a page.
        var handledInside = e.Handled && ReferenceEquals(sender, this.panel);

        // In notches, positive scrolling up, as the controller takes it.
        var notches = properties.MouseWheelDelta / 120.0;
        var (nested, scroller, passedScrollable) = this.NestedScrollerState(e.OriginalSource, notches);
        if ((e.KeyModifiers & (VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift)) != 0)
        {
            // Ctrl zooms and Shift scrolls sideways, neither of which moves the stack. A scroll viewer may still map
            // Shift to vertical scrolling where there is nothing to scroll sideways, as the stack's own has not, so it
            // is kept from it; Ctrl is left to whoever zooms, and should the stack's own scroll viewer move on it, the
            // controller brings it to rest on a page as after any other scrolling it did not do itself.
            if (nested == NestedScroll.None && (e.KeyModifiers & VirtualKeyModifiers.Shift) != 0)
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

        if (handledInside && !passedScrollable)
        {
            // A control inside the page used the wheel itself, a focused NumberBox, a ScrollView or a map say: the
            // stack must not also move. A scroll viewer with something to scroll is judged by its offset below instead,
            // because it may mark the wheel handled at its end too.
            return;
        }

        // The timestamp is in microseconds.
        var result = this.controller.OnWheel(notches, point.Timestamp / 1000, nested);

        // Whatever the stack made of it, the wheel is never for its own scroll viewer, which would scroll natively and
        // fight the snapping: the stack moves only through the controller. A scroll viewer inside the page had its
        // turn already, deeper in the route, so this takes nothing from it, even from one that does not mark the
        // wheel handled.
        e.Handled = true;
        if (result == WheelResult.NotHandled)
        {
            // A scroll viewer inside the page scrolls. WinUI's never chains the wheel on to the one around it, and on Uno
            // one at its end that does not chain is kept from it, see OnLimitScrollerWheel.
            return;
        }

        if (result == WheelResult.BlockedAtNestedLimit && scroller is not null)
        {
            if (this.ScrollLimitFeedback != ScrollLimitFeedback.None)
            {
                this.scrollLimitIndicator.Push(scroller, direction, this.IsAnimationEnabled);
            }

            this.ScrollLimitReached?.Invoke(this, new ScrollLimitReachedEventArgs(scroller, direction));
        }
    }

    private void OnPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        // Tunnels, so the stack sees a key before the focused control does, and decides by what that control is
        // whether the key is the control's or the stack's.
        if (e.Handled)
        {
            return;
        }

        var source = e.OriginalSource;
        var ctrl = IsControlDown();
        var ownsKeys = !ConsumesNavigationKeys(source, this);
        PageStackKey? key = e.Key switch
        {
            VirtualKey.PageDown when !IsMultilineTextBox(source) => PageStackKey.PageDown,
            VirtualKey.PageUp when !IsMultilineTextBox(source) => PageStackKey.PageUp,
            VirtualKey.Down when ownsKeys && !ctrl => PageStackKey.Down,
            VirtualKey.Up when ownsKeys && !ctrl => PageStackKey.Up,
            VirtualKey.Home when ownsKeys || ctrl => PageStackKey.Home,
            VirtualKey.End when ownsKeys || ctrl => PageStackKey.End,
            _ => null,
        };

        if (key is { } pageKey && this.controller.OnKey(pageKey))
        {
            e.Handled = true;
        }
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        // Clicking empty page space should still give the stack keyboard focus for Page Up/Down.
        if (!this.IsFocusWithin())
        {
            this.Focus(FocusState.Pointer);
        }
#if !SUNDEW_WINUI

        if (e.Pointer.PointerDeviceType != PointerDeviceType.Mouse)
        {
            this.pan.OnContactPressed(e.Pointer.PointerId);
        }
#endif
    }
#if !SUNDEW_WINUI

    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (e.Pointer.PointerDeviceType != PointerDeviceType.Mouse)
        {
            this.pan.OnContactReleased(e.Pointer.PointerId);
        }
    }

    /// <summary>
    /// A contact was canceled, as Uno's scroll viewer does when it takes a touch contact over to pan: the finger is still
    /// down, and its release goes to the pan rather than to the stack.
    /// </summary>
    private void OnPointerCanceled(object sender, PointerRoutedEventArgs e)
    {
        if (e.Pointer.PointerDeviceType != PointerDeviceType.Mouse)
        {
            this.pan.OnContactCanceled(e.Pointer.PointerId);
        }
    }

    private void OnPanelPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (e.Pointer.PointerDeviceType == PointerDeviceType.Mouse)
        {
            this.HookLimitScrollers(e.OriginalSource);
        }
    }

    /// <summary>
    /// Hooks the scroll viewers inside a page under the pointer, so that each keeps a wheel it cannot use at its end, if
    /// it does not chain, from the scroll viewers around it, see <see cref="OnLimitScrollerWheel"/>. Done as the pointer
    /// moves over them, before the wheel turns there.
    /// </summary>
    private void HookLimitScrollers(object? source)
    {
        for (var current = source as DependencyObject; current is not null && !ReferenceEquals(current, this.scrollViewer); current = VisualTreeHelper.GetParent(current))
        {
            if (current is ScrollViewer nested && !LimitScrollers.TryGetValue(nested, out _))
            {
                LimitScrollers.Add(nested, LimitScrollerWheelHandler);
                nested.AddHandler(PointerWheelChangedEvent, LimitScrollerWheelHandler, true);
            }
        }
    }
#endif

    private bool IsFocusWithin()
    {
        if (this.XamlRoot is not { } root || FocusManager.GetFocusedElement(root) is not DependencyObject focused)
        {
            return false;
        }

        for (DependencyObject? current = focused; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, this))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Finds the stack's own vertical scrollbar and its thumbs, which WinUI's scroll viewer makes from its template and
    /// whose drag events do not route. A scrollbar that is collapsed has no template applied yet, so its thumbs are
    /// looked for again when it is first sized.
    /// </summary>
    private void HookScrollBar()
    {
        var bar = ScrollLimitIndicator.FindVerticalScrollBar(this.scrollViewer);
        if (!ReferenceEquals(bar, this.verticalScrollBar))
        {
            if (this.verticalScrollBar is { } previous)
            {
                previous.Scroll -= this.OnScrollBarScroll;
                previous.SizeChanged -= this.OnScrollBarSizeChanged;
                previous.RemoveHandler(PointerWheelChangedEvent, new PointerEventHandler(this.OnPointerWheelChanged));
            }

            this.verticalScrollBar = bar;
            if (bar is not null)
            {
                bar.Scroll += this.OnScrollBarScroll;
                bar.SizeChanged += this.OnScrollBarSizeChanged;

                // The wheel over the scrollbar is routed to the scroll viewer without passing the panel.
                bar.AddHandler(PointerWheelChangedEvent, new PointerEventHandler(this.OnPointerWheelChanged), true);
            }
        }

        this.HookThumbs();
    }

    private void HookThumbs()
    {
        if (this.verticalScrollBar is not { } bar)
        {
            return;
        }

        foreach (var thumb in ScrollLimitIndicator.Descendants<Thumb>(bar))
        {
            if (!this.hookedThumbs.Contains(thumb))
            {
                thumb.DragStarted += this.OnThumbDragStarted;
                thumb.DragCompleted += this.OnThumbDragCompleted;
                this.hookedThumbs.Add(thumb);
            }
        }
    }

    private void OnScrollBarSizeChanged(object sender, SizeChangedEventArgs e) => this.HookThumbs();

    private void OnThumbDragStarted(object sender, DragStartedEventArgs e)
    {
        this.isThumbDragging = true;
        this.ForgetRequests();
        this.controller.OnThumbDragStarted();
    }

    private void OnThumbDragCompleted(object sender, DragCompletedEventArgs e)
    {
        this.isThumbDragging = false;
        this.controller.OnThumbDragCompleted();
    }

#if SUNDEW_WINUI
    /// <summary>
    /// Touch and the precision touchpad pan the scroll viewer through DirectManipulation on WinUI, rather than sending
    /// wheel events: the stack scrolls freely while it lasts, inertia included, and comes to rest on a page after.
    /// </summary>
    private void OnDirectManipulationStarted(object? sender, object e)
    {
        if (this.isThumbDragging)
        {
            // Dragging the thumb is free scrolling already.
            return;
        }

        this.ForgetRequests();
        this.controller.OnGestureStarted();
    }

    private void OnDirectManipulationCompleted(object? sender, object e)
    {
        if (!this.isThumbDragging)
        {
            this.controller.OnGestureEnded();
        }
    }
#endif

    private void OnScrollBarScroll(object sender, ScrollEventArgs e)
    {
#if !SUNDEW_WINUI
        if (e.ScrollEventType is ScrollEventType.SmallIncrement or ScrollEventType.SmallDecrement or ScrollEventType.LargeIncrement or ScrollEventType.LargeDecrement)
        {
            // Uno's scroll viewer animates its own change for the click, reporting it as intermediate views, which are
            // no pan; the stack's step overrides it.
            this.pan.OnScrollBarStep(this.clock.Elapsed);
        }

#endif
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

    private void OnBringIntoViewRequested(UIElement sender, BringIntoViewRequestedEventArgs e)
    {
        if (e.TargetElement is not { } target)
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
            rect = new Rect(0, 0, target.ActualSize.X, target.ActualSize.Y);
        }

        Rect bounds;
        try
        {
            bounds = target.TransformToVisual(this.panel).TransformBounds(rect);
        }
        catch (ArgumentException)
        {
            return;
        }

        if (this.controller.BringIntoView(index, bounds.Top, bounds.Bottom))
        {
            // The stack's own scroll viewer would bring it into view as well, by scrolling natively.
            e.Handled = true;
        }
    }

    /// <summary>
    /// Tells what a scroll viewer inside a page, under the pointer, makes of the wheel: the innermost one with
    /// something to scroll in that direction gets it; one at its end that does not chain stops it; otherwise the stack
    /// does. A nested scroll viewer starts its own change asynchronously, so its offset is still the one from before
    /// this wheel event, which is the one to judge by.
    /// </summary>
    /// <returns>What happens to the wheel, the scroll viewer it happens in, and whether the route passed a scroll viewer
    /// with something to scroll vertically, which may have marked the wheel handled.</returns>
    private (NestedScroll State, ScrollViewer? Scroller, bool PassedScrollable) NestedScrollerState(object? source, double notches)
    {
        var passedScrollable = false;
        for (var current = source as DependencyObject; current is not null && !ReferenceEquals(current, this.scrollViewer); current = VisualTreeHelper.GetParent(current))
        {
            if (current is not ScrollViewer nested || nested.VerticalScrollMode == ScrollMode.Disabled)
            {
                continue;
            }

            // A scroll viewer with nothing to scroll, the one inside every TextBox say, does not use the wheel.
            passedScrollable |= nested.ScrollableHeight > PageSnapGeometry.Epsilon;
            var state = this.EvaluateNestedScroller(nested, notches);
            if (state != NestedScroll.None)
            {
                return (state, nested, passedScrollable);
            }
        }

        return (NestedScroll.None, null, passedScrollable);
    }

    /// <summary>
    /// Tells what a scroll viewer inside a page makes of the wheel, see <see cref="PageStackController.EvaluateNestedScroller"/>.
    /// </summary>
    private NestedScroll EvaluateNestedScroller(ScrollViewer nested, double notches)
    {
        var chains = this.IsNestedScrollChainingEnabled && !this.OptsOutOfChaining(nested) && nested.IsVerticalScrollChainingEnabled;

        // The scrollable height accounts for zoom, which the extent does not.
        var viewport = nested.ViewportHeight;
        var extent = nested.ScrollableHeight + viewport;
        return PageStackController.EvaluateNestedScroller(nested.VerticalOffset, extent, viewport, notches, chains);
    }

    /// <summary>
    /// Gets a value indicating whether a scroll viewer inside a page keeps the wheel to itself at its ends, by the
    /// IsScrollChainingEnabled attached property set to false on it or on an element around it, up to the next scroll
    /// viewer out. Attached properties do not inherit in WinUI, and a ListView, a GridView or a TreeView does not pass
    /// this one on to the scroll viewer in its template, where it would otherwise have to be set.
    /// </summary>
    private bool OptsOutOfChaining(ScrollViewer nested)
    {
        for (DependencyObject? current = nested; current is not null && !ReferenceEquals(current, this.panel); current = VisualTreeHelper.GetParent(current))
        {
            if (current is ScrollViewer && !ReferenceEquals(current, nested))
            {
                return false;
            }

            if (!GetIsScrollChainingEnabled(current))
            {
                return true;
            }
        }

        return false;
    }
}
