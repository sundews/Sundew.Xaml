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
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;
using XamlVisibility = Microsoft.UI.Xaml.Visibility;

/// <summary>
/// Shows that a scroll viewer inside a page is at its end: a glow at that end of its scrollbar, drawn over the page
/// stack, and its thumb squashed against the end. Without a visible scrollbar the glow runs along the scroll viewer's
/// edge instead.
/// </summary>
/// <remarks>
/// Neither WinUI nor Uno lets a control paint itself, so the glow is a rectangle on a canvas that lies over the stack's
/// scroll viewer, filled with a gradient that fades away from the end that was reached.
/// </remarks>
internal sealed partial class ScrollLimitIndicator : Canvas
{
    private const double GlowLength = 56;
    private const double EdgeGlowLength = 28;
    private const double MinGlowWidth = 6;

    /// <summary>
    /// The state of a scroll viewer's template that shows its scrollbars as the thin indicators a mouse gets. WinUI's
    /// scroll viewer goes to it when the pointer moves over it and back to NoIndicator a while after, which on a
    /// system that hides scrollbars leaves nothing to show the feedback on.
    /// </summary>
    private const string MouseIndicatorState = "MouseIndicator";

    /// <summary>
    /// The state of a scroll viewer's template that hides its scrollbars.
    /// </summary>
    private const string NoIndicatorState = "NoIndicator";

    /// <summary>
    /// The name of the thumb of the default vertical scrollbar template that the mouse drags, as opposed to the one of
    /// the touch indicator.
    /// </summary>
    private const string VerticalThumbName = "VerticalThumb";

    private static readonly Color FallbackAccent = Color.FromArgb(255, 0, 120, 212);

    private readonly PageStack owner;
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly ScrollLimitPulse pulse = new();
    private readonly Rectangle glowShape;
    private readonly GradientStop edgeStop = new() { Offset = 0 };
    private readonly GradientStop clearStop = new() { Offset = 1 };
    private readonly LinearGradientBrush glowBrush;
    private readonly ScaleTransform squash = new();
    private ScrollViewer? scroller;
    private ScrollBar? scrollBar;
    private FrameworkElement? thumbBody;
    private object? thumbTransform;
    private VisualStateGroup? indicatorStates;
    private bool showsIndicators;
    private object? indicatorModeBefore;
    private bool animate;
    private bool frameRequested;
    private double strength;

    public ScrollLimitIndicator(PageStack owner)
    {
        this.owner = owner;
        this.IsHitTestVisible = false;
        this.glowBrush = new LinearGradientBrush { GradientStops = { this.edgeStop, this.clearStop } };
        this.glowShape = new Rectangle { Fill = this.glowBrush, Visibility = XamlVisibility.Collapsed };
        this.Children.Add(this.glowShape);

        // A canvas does not clip what it holds, and the glow of a scroller partly scrolled out of the stack must not
        // be drawn outside it.
        this.SizeChanged += (_, e) => this.Clip = new RectangleGeometry { Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height) };
    }

    public ScrollViewer? Scroller => this.scroller;

    public bool IsActive => this.scroller is not null;

    public int Direction => this.pulse.Direction;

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
        this.strength = 0;
        this.glowShape.Visibility = XamlVisibility.Collapsed;
        if (this.frameRequested)
        {
            this.frameRequested = false;
            CompositionTarget.Rendering -= this.OnRendering;
        }
    }

    /// <summary>
    /// Finds the scrollbar of <paramref name="target"/> itself, in its template. What it scrolls, scroll viewers inside
    /// it included, is not looked through: a list's items could be many.
    /// </summary>
    /// <param name="target">The scroll viewer.</param>
    /// <returns>The vertical scrollbar, or null if the template has none.</returns>
    internal static ScrollBar? FindVerticalScrollBar(ScrollViewer target) => FindVerticalScrollBarIn(target);

    /// <summary>
    /// Gets the descendants of <paramref name="parent"/> of a type, depth first.
    /// </summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <param name="parent">The element to look in.</param>
    /// <returns>The descendants.</returns>
    internal static IEnumerable<T> Descendants<T>(DependencyObject parent)
        where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var descendant in Descendants<T>(child))
            {
                yield return descendant;
            }
        }
    }

    private static ScrollBar? FindVerticalScrollBarIn(DependencyObject parent)
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is ScrollBar { Orientation: Orientation.Vertical } bar)
            {
                return bar;
            }

            if (child is ScrollContentPresenter or ScrollViewer)
            {
                continue;
            }

            if (FindVerticalScrollBarIn(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the thumb to squash: WinUI's scrollbar has one for the mouse and one for the touch indicator, and its
    /// visual states collapse whichever is not in use. The one that is shown, if one is; otherwise the mouse's, which
    /// the feedback is about to show by putting the scroll viewer in its MouseIndicator state, which reaches the
    /// scrollbar a moment later. With a template that names its thumbs differently, the first.
    /// </summary>
    private static Thumb? FindThumb(ScrollBar bar)
    {
        Thumb? named = null;
        Thumb? first = null;
        foreach (var thumb in Descendants<Thumb>(bar))
        {
            if (thumb.ActualHeight > 0 && IsShownWithin(thumb, bar))
            {
                return thumb;
            }

            first ??= thumb;
            if (thumb.Name == VerticalThumbName)
            {
                named = thumb;
            }
        }

        return named ?? first;
    }

    /// <summary>
    /// Finds the element to squash inside the thumb: the first one that has no render transform at all. The theme may
    /// set or animate the thumb's own transform (Fluent narrows the thumb with it while the scrollbar is collapsed),
    /// and an element whose transform the theme set is never touched, so that nothing the theme does is overwritten.
    /// </summary>
    private static FrameworkElement? FindSquashable(Thumb thumb)
    {
        foreach (var element in Descendants<FrameworkElement>(thumb))
        {
            if (element.RenderTransform is null || element.RenderTransform is MatrixTransform { Matrix.IsIdentity: true })
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets a value indicating whether <paramref name="element"/> and every element above it up to
    /// <paramref name="root"/> are visible.
    /// </summary>
    private static bool IsShownWithin(UIElement element, DependencyObject root)
    {
        for (DependencyObject? current = element; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is UIElement { Visibility: XamlVisibility.Collapsed })
            {
                return false;
            }

            if (ReferenceEquals(current, root))
            {
                return true;
            }
        }

        return true;
    }

    private static void Restore(DependencyObject element, DependencyProperty property, object? localValue)
    {
        if (localValue == DependencyProperty.UnsetValue)
        {
            element.ClearValue(property);
        }
        else
        {
            element.SetValue(property, localValue);
        }
    }

    private Color AccentColor()
    {
        if (this.owner.ScrollLimitColor is { } color)
        {
            return color;
        }

        // The accent the user chose for the system. The application's resources hold it, through the theme
        // resources every WinUI and Uno application merges in.
        var resources = Application.Current?.Resources;
        if (resources is not null && resources.TryGetValue("SystemAccentColor", out var resource) && resource is Color accent)
        {
            return accent;
        }

        return FallbackAccent;
    }

    private void Attach(ScrollViewer target)
    {
        this.scroller = target;
        this.ShowIndicators(target);
        this.scrollBar = FindVerticalScrollBar(target);
        if (this.scrollBar is null || FindThumb(this.scrollBar) is not { } thumb)
        {
            return;
        }

        this.thumbBody = FindSquashable(thumb);
        if (this.thumbBody is not null)
        {
            // Restored exactly: the local value if there was one, otherwise none, so that the template's own value
            // shows through again.
            this.thumbTransform = this.thumbBody.ReadLocalValue(UIElement.RenderTransformProperty);
        }
    }

    /// <summary>
    /// Shows the scrollbars of <paramref name="target"/> while the feedback lasts, if the system hides them. The scroll
    /// viewer's own template does that with the MouseIndicator state of its ScrollingIndicatorStates, which sets the
    /// indicator mode of its scrollbars. A template without that state gets the scrollbar's indicator mode set
    /// instead, and restored exactly afterwards.
    /// </summary>
    private void ShowIndicators(ScrollViewer target)
    {
        if (VisualTreeHelper.GetChildrenCount(target) > 0 && VisualTreeHelper.GetChild(target, 0) is FrameworkElement templateRoot)
        {
            foreach (var group in VisualStateManager.GetVisualStateGroups(templateRoot))
            {
                foreach (var state in group.States)
                {
                    if (state.Name == MouseIndicatorState)
                    {
                        this.indicatorStates = group;
                    }
                }
            }
        }

        if (this.indicatorStates is not null)
        {
            this.KeepIndicatorsShown(target);
            return;
        }

        if (FindVerticalScrollBar(target) is { } bar && bar.IndicatorMode == ScrollingIndicatorMode.None)
        {
            this.indicatorModeBefore = bar.ReadLocalValue(ScrollBar.IndicatorModeProperty);
            bar.IndicatorMode = ScrollingIndicatorMode.MouseIndicator;
        }
    }

    /// <summary>
    /// Goes to the MouseIndicator state whenever the scroll viewer has hidden its scrollbars. It hides them by itself a
    /// while after the pointer last moved, or after it scrolled, which may well be during the feedback. Scrollbars
    /// shown in any other way, the full scrollbar or the touch indicator, are left as they are.
    /// </summary>
    private void KeepIndicatorsShown(ScrollViewer target)
    {
        var current = this.indicatorStates?.CurrentState?.Name;
        if ((current is null || current == NoIndicatorState) && VisualStateManager.GoToState(target, MouseIndicatorState, true))
        {
            this.showsIndicators = true;
        }
    }

    private void Detach()
    {
        if (this.thumbBody is not null)
        {
            Restore(this.thumbBody, UIElement.RenderTransformProperty, this.thumbTransform);
        }

        if (this.scroller is { } target)
        {
            // Hidden again as the scroll viewer itself would hide them, with its own delayed transition, but only if
            // they are still shown the way the feedback showed them: the scroll viewer may have moved on by itself,
            // the pointer having moved over the scrollbar say.
            if (this.showsIndicators && this.indicatorStates is { CurrentState.Name: MouseIndicatorState })
            {
                VisualStateManager.GoToState(target, NoIndicatorState, true);
            }

            if (this.indicatorModeBefore is not null && this.scrollBar is { } bar)
            {
                Restore(bar, ScrollBar.IndicatorModeProperty, this.indicatorModeBefore);
            }
        }

        this.scroller = null;
        this.scrollBar = null;
        this.thumbBody = null;
        this.thumbTransform = null;
        this.indicatorStates = null;
        this.showsIndicators = false;
        this.indicatorModeBefore = null;
    }

    /// <summary>
    /// Asks for <see cref="Update"/> before the next frame, once: WinUI's per frame event is subscribed to only while a
    /// frame is wanted, so that an idle stack costs nothing.
    /// </summary>
    private void RequestFrame()
    {
        if (this.frameRequested || this.XamlRoot is null)
        {
            return;
        }

        this.frameRequested = true;
        CompositionTarget.Rendering += this.OnRendering;
    }

    private void OnRendering(object? sender, object e)
    {
        CompositionTarget.Rendering -= this.OnRendering;
        this.frameRequested = false;
        if (this.IsActive)
        {
            this.Update();
            this.RequestFrame();
        }
    }

    private void Update()
    {
        var now = this.clock.Elapsed;
        if (this.scroller is not { } target || this.pulse.IsDoneAt(now) || target.XamlRoot is null || !ReferenceEquals(target.XamlRoot, this.XamlRoot))
        {
            this.Clear();
            return;
        }

        var current = this.pulse.StrengthAt(now);
        this.KeepIndicatorsShown(target);

        // Under reduced motion the glow is a still color change: on at full strength, then off.
        if (this.animate)
        {
            this.strength = current;
        }
        else
        {
            this.strength = current > 0 ? 1 : 0;
        }

        var atBottom = this.pulse.Direction > 0;
        if (this.animate && this.thumbBody is { } body && body.ActualHeight > 0)
        {
            // Scaled about the end that was pushed against, which the scale's center says, so that the element's
            // render transform origin is left alone too.
            this.squash.CenterY = atBottom ? body.ActualHeight : 0;
            this.squash.ScaleY = ScrollLimitPulse.ThumbScale(this.strength, body.ActualHeight);
            if (!ReferenceEquals(body.RenderTransform, this.squash))
            {
                body.RenderTransform = this.squash;
            }
        }

        Rect glow;
        try
        {
            glow = this.GlowBounds(target, atBottom);
        }
        catch (ArgumentException)
        {
            // The scroller left this stack's visual tree between two frames.
            this.Clear();
            return;
        }

        this.Draw(glow, atBottom);
    }

    /// <summary>
    /// Gets where the glow goes, through the transform from the scrollbar or the scroller to this canvas, which also
    /// accounts for the page stack's scrolling and for any render transform in between.
    /// </summary>
    private Rect GlowBounds(ScrollViewer target, bool atBottom)
    {
        if (this.scrollBar is { } bar && bar.ActualHeight > 0 && IsShownWithin(bar, target) && target.ComputedVerticalScrollBarVisibility == XamlVisibility.Visible)
        {
            var barOrigin = bar.TransformToVisual(this).TransformPoint(default);
            var width = Math.Max(bar.ActualWidth, MinGlowWidth);
            var length = Math.Min(GlowLength, bar.ActualHeight * 0.35);
            var left = barOrigin.X + bar.ActualWidth - width;
            var top = atBottom ? barOrigin.Y + bar.ActualHeight - length : barOrigin.Y;
            return new Rect(left, top, width, length);
        }

        var origin = target.TransformToVisual(this).TransformPoint(default);
        var edgeLength = Math.Max(0, Math.Min(EdgeGlowLength, target.ActualHeight * 0.25));
        var edgeTop = atBottom ? origin.Y + target.ActualHeight - edgeLength : origin.Y;
        return new Rect(origin.X, edgeTop, Math.Max(0, target.ActualWidth), edgeLength);
    }

    private void Draw(Rect glow, bool atBottom)
    {
        if (this.strength <= 0 || glow.Width <= 0 || glow.Height <= 0)
        {
            this.glowShape.Visibility = XamlVisibility.Collapsed;
            return;
        }

        var accent = this.AccentColor();
        this.edgeStop.Color = Color.FromArgb((byte)(230 * this.strength), accent.R, accent.G, accent.B);
        this.clearStop.Color = Color.FromArgb(0, accent.R, accent.G, accent.B);
        this.glowBrush.StartPoint = new Point(0, atBottom ? 1 : 0);
        this.glowBrush.EndPoint = new Point(0, atBottom ? 0 : 1);

        var radius = Math.Min(glow.Width / 2, 4);
        this.glowShape.RadiusX = radius;
        this.glowShape.RadiusY = radius;
        this.glowShape.Width = glow.Width;
        this.glowShape.Height = glow.Height;
        SetLeft(this.glowShape, glow.X);
        SetTop(this.glowShape, glow.Y);
        this.glowShape.Visibility = XamlVisibility.Visible;
    }
}
