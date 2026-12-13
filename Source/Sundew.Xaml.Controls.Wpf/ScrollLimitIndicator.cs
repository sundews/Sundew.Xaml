// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ScrollLimitIndicator.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;

/// <summary>
/// Shows that a scroll viewer inside a page is at its end: a glow at that end of its scrollbar, drawn over the page
/// stack, and its thumb squashed against the end. Without a visible scrollbar the glow runs along the scroll viewer's
/// edge instead.
/// </summary>
internal sealed class ScrollLimitIndicator : FrameworkElement
{
    private const double GlowLength = 56;
    private const double EdgeGlowLength = 28;
    private const double MinGlowWidth = 6;

    private readonly PageStack owner;
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly ScrollLimitPulse pulse = new();

    // Drawn into from every frame without asking for layout or a new render pass of this element.
    private readonly DrawingGroup drawing = new();
    private ScrollViewer? scroller;
    private ScrollBar? scrollBar;
    private FrameworkElement? thumbBody;
    private ScaleTransform? squash;
    private object thumbTransform = DependencyProperty.UnsetValue;
    private object thumbOrigin = DependencyProperty.UnsetValue;
    private bool animate;
    private bool frameRequested;
    private TimeSpan lastRenderingTime = TimeSpan.MinValue;
    private Rect glow = Rect.Empty;
    private double strength;
    private int direction;

    public ScrollLimitIndicator(PageStack owner)
    {
        this.owner = owner;
        this.IsHitTestVisible = false;
        this.ClipToBounds = true;
        this.Focusable = false;
    }

    public ScrollViewer? Scroller => this.scroller;

    public bool IsActive => this.scroller is not null;

    public int Direction => this.pulse.Direction;

    /// <summary>
    /// Gets the system accent color, read anew each time so that the glow follows a change of it in the settings.
    /// </summary>
    /// <remarks>
    /// Before .NET 9, WPF has no accent color, and the DWM colorization color, which Windows derives from the accent
    /// color, is the nearest there is. The selection highlight color would not do: it stays blue whatever the accent.
    /// Only the red, green and blue are used, so the colorization color's own alpha does not matter.
    /// </remarks>
#if NET9_0_OR_GREATER
    private static Color AccentColor => SystemColors.AccentColor;
#else
    private static Color AccentColor => SystemParameters.WindowGlassColor;
#endif

    /// <summary>
    /// Shows, or strengthens, the feedback that <paramref name="target"/> is at its end.
    /// </summary>
    /// <param name="target">The scroll viewer.</param>
    /// <param name="pushDirection">+1 if it is at its bottom, -1 if at its top.</param>
    /// <param name="useAnimation">Whether to squash the thumb and fade smoothly, rather than show a still glow.</param>
    public void Push(ScrollViewer target, int pushDirection, bool useAnimation)
    {
        if (!ReferenceEquals(target, this.scroller))
        {
            this.Clear();
            this.Attach(target);
        }

        this.animate = useAnimation;
        this.pulse.Push(pushDirection, this.clock.Elapsed);
        this.Update();
        this.RequestFrame();
    }

    /// <summary>
    /// Takes the feedback away at once, when the user scrolls the other way say.
    /// </summary>
    public void Clear()
    {
        this.pulse.Clear();
        this.Detach();
        this.StopFrames();
        this.glow = Rect.Empty;
        this.strength = 0;
        this.Redraw();
    }

    /// <summary>
    /// Draws the glow again, when its color changed say.
    /// </summary>
    public void Redraw()
    {
        using var context = this.drawing.Open();
        if (this.strength <= 0 || this.glow.IsEmpty || this.glow.Width <= 0 || this.glow.Height <= 0)
        {
            return;
        }

        var accent = this.owner.ScrollLimitColor ?? AccentColor;
        var edge = Color.FromArgb((byte)(230 * this.strength), accent.R, accent.G, accent.B);
        var clear = Color.FromArgb(0, accent.R, accent.G, accent.B);
        var atBottom = this.direction > 0;
        var brush = new LinearGradientBrush(edge, clear, new Point(0, atBottom ? 1 : 0), new Point(0, atBottom ? 0 : 1));
        brush.Freeze();

        var radius = Math.Min(this.glow.Width / 2, 4);
        context.DrawRoundedRectangle(brush, null, this.glow, radius, radius);
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        drawingContext.DrawDrawing(this.drawing);
    }

    private static void Restore(DependencyObject element, DependencyProperty property, object value)
    {
        if (value == DependencyProperty.UnsetValue)
        {
            element.ClearValue(property);
        }
        else if (value is BindingExpressionBase binding)
        {
            BindingOperations.SetBinding(element, property, binding.ParentBindingBase);
        }
        else
        {
            element.SetValue(property, value);
        }
    }

    private void Attach(ScrollViewer target)
    {
        this.scroller = target;
        this.scrollBar = target.Template?.FindName("PART_VerticalScrollBar", target) as ScrollBar
            ?? Descendants(target).OfType<ScrollBar>().FirstOrDefault(bar => bar.Orientation == Orientation.Vertical && ReferenceEquals(bar.TemplatedParent, target));

        // WPF scrollbars do not hide on their own, so there is nothing to show here. The body inside the thumb is
        // squashed rather than the thumb itself, whose own transform a theme may set or animate.
        if (this.scrollBar?.Track?.Thumb is { } thumb && VisualTreeHelper.GetChildrenCount(thumb) > 0)
        {
            this.thumbBody = VisualTreeHelper.GetChild(thumb, 0) as FrameworkElement;
        }

        if (this.thumbBody is not null)
        {
            this.thumbTransform = this.thumbBody.ReadLocalValue(RenderTransformProperty);
            this.thumbOrigin = this.thumbBody.ReadLocalValue(RenderTransformOriginProperty);
        }
    }

    private void Detach()
    {
        if (this.thumbBody is not null && this.squash is not null)
        {
            // Only what was there before goes back: a value of its own if it had one, otherwise whatever the
            // template or style gives it.
            Restore(this.thumbBody, RenderTransformProperty, this.thumbTransform);
            Restore(this.thumbBody, RenderTransformOriginProperty, this.thumbOrigin);
        }

        this.scroller = null;
        this.scrollBar = null;
        this.thumbBody = null;
        this.squash = null;
        this.thumbTransform = DependencyProperty.UnsetValue;
        this.thumbOrigin = DependencyProperty.UnsetValue;
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
    }

    private void RequestFrame()
    {
        if (this.frameRequested || PresentationSource.FromVisual(this) is null)
        {
            return;
        }

        this.frameRequested = true;
        CompositionTarget.Rendering += this.OnRendering;
    }

    private void StopFrames()
    {
        if (this.frameRequested)
        {
            this.frameRequested = false;
            CompositionTarget.Rendering -= this.OnRendering;
        }
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        // WPF may raise Rendering more than once for the same frame: only a new frame moves the feedback on.
        if (e is RenderingEventArgs rendering)
        {
            if (rendering.RenderingTime == this.lastRenderingTime)
            {
                return;
            }

            this.lastRenderingTime = rendering.RenderingTime;
        }

        this.StopFrames();
        if (this.IsActive)
        {
            this.Update();
            this.RequestFrame();
        }
    }

    private void Update()
    {
        var now = this.clock.Elapsed;
        if (this.scroller is not { } target || this.pulse.IsDoneAt(now) || !target.IsDescendantOf(this.owner))
        {
            this.Clear();
            return;
        }

        var current = this.pulse.StrengthAt(now);

        // Under reduced motion the glow is a still color change: on at full strength, then off.
        if (this.animate)
        {
            this.strength = current;
        }
        else
        {
            this.strength = current > 0 ? 1 : 0;
        }

        this.direction = this.pulse.Direction;
        var atBottom = this.direction > 0;

        if (this.animate && this.thumbBody is { } body && body.ActualHeight > 0)
        {
            if (this.squash is null)
            {
                this.squash = new ScaleTransform();
                body.RenderTransform = this.squash;
            }

            body.RenderTransformOrigin = new Point(0.5, atBottom ? 1 : 0);
            this.squash.ScaleY = ScrollLimitPulse.ThumbScale(this.strength, body.ActualHeight);
        }

        this.glow = Rect.Empty;
        if (this.scrollBar is { IsVisible: true } bar && bar.ActualHeight > 0 && bar.IsDescendantOf(this.owner))
        {
            var barOrigin = bar.TransformToVisual(this).Transform(default);
            var width = Math.Max(bar.ActualWidth, MinGlowWidth);
            var length = Math.Min(GlowLength, bar.ActualHeight * 0.35);
            var left = barOrigin.X + bar.ActualWidth - width;
            var top = atBottom ? barOrigin.Y + bar.ActualHeight - length : barOrigin.Y;
            this.glow = new Rect(left, top, width, length);
        }
        else
        {
            var origin = target.TransformToVisual(this).Transform(default);
            var length = Math.Min(EdgeGlowLength, target.ActualHeight * 0.25);
            var top = atBottom ? origin.Y + target.ActualHeight - length : origin.Y;
            this.glow = new Rect(origin.X, top, target.ActualWidth, length);
        }

        this.Redraw();
    }
}
