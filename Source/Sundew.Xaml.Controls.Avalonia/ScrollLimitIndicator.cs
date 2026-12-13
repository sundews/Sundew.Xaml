// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ScrollLimitIndicator.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;
using System.Diagnostics;
using System.Linq;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;

/// <summary>
/// Shows that a scroll viewer inside a page is at its end: a glow at that end of its scrollbar, drawn over the page
/// stack, and its thumb squashed against the end. Without a visible scrollbar the glow runs along the scroll viewer's
/// edge instead.
/// </summary>
internal sealed class ScrollLimitIndicator : Control
{
    private const double GlowLength = 56;
    private const double EdgeGlowLength = 28;
    private const double MinGlowWidth = 6;

    private static readonly Color FallbackAccent = Color.FromRgb(0, 120, 212);

    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly ScrollLimitPulse pulse = new();
    private ScrollViewer? scroller;
    private ScrollBar? scrollBar;
    private Control? thumbBody;

    // The squash is set at animation priority, above whatever the thumb body had from a local value, a style, its
    // template or a binding, so that taking it away gives that value back as it was rather than pinning a copy of it.
    private ScaleTransform? squash;
    private IDisposable? squashHandle;
    private IDisposable? originHandle;
    private int originDirection;
    private bool? allowAutoHide;
    private bool animate;
    private bool frameRequested;
    private Rect glow;
    private double strength;
    private int direction;

    public ScrollLimitIndicator()
    {
        this.IsHitTestVisible = false;
        this.ClipToBounds = true;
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
        this.glow = default;
        this.strength = 0;
        this.InvalidateVisual();
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        if (this.strength <= 0 || this.glow.Width <= 0 || this.glow.Height <= 0)
        {
            return;
        }

        var accent = this.AccentColor();
        var edge = Color.FromArgb((byte)(230 * this.strength), accent.R, accent.G, accent.B);
        var clear = Color.FromArgb(0, accent.R, accent.G, accent.B);
        var atBottom = this.direction > 0;
        var brush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, atBottom ? 1 : 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, atBottom ? 0 : 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(edge, 0), new GradientStop(clear, 1) },
        };

        var radius = Math.Min(this.glow.Width / 2, 4);
        context.DrawRectangle(brush, null, new RoundedRect(this.glow, radius));
    }

    private Color AccentColor()
    {
        if (this.FindAncestorOfType<PageStack>() is { ScrollLimitColor: { } color })
        {
            return color;
        }

        return this.TryFindResource("SystemAccentColor", this.ActualThemeVariant, out var resource) && resource is Color accent
            ? accent
            : FallbackAccent;
    }

    private void Attach(ScrollViewer target)
    {
        this.scroller = target;
        this.scrollBar = target.GetVisualDescendants()
            .OfType<ScrollBar>()
            .FirstOrDefault(bar => bar.Orientation == Orientation.Vertical && ReferenceEquals(bar.TemplatedParent, target));
        if (this.scrollBar is null)
        {
            return;
        }

        // An auto hiding scrollbar is shown while the feedback lasts.
        this.allowAutoHide = this.scrollBar.AllowAutoHide;
        this.scrollBar.SetCurrentValue(ScrollBar.AllowAutoHideProperty, false);

        // The body inside the thumb is squashed rather than the thumb itself, whose own transform the theme may
        // animate: Fluent narrows the thumb with it while the scrollbar is collapsed.
        this.thumbBody = this.scrollBar.GetVisualDescendants().OfType<Thumb>().FirstOrDefault()?.GetVisualChildren().OfType<Control>().FirstOrDefault();
    }

    private void Detach()
    {
        this.squashHandle?.Dispose();
        this.originHandle?.Dispose();
        this.squashHandle = null;
        this.originHandle = null;
        this.squash = null;

        if (this.scrollBar is not null && this.allowAutoHide is { } autoHide)
        {
            this.scrollBar.SetCurrentValue(ScrollBar.AllowAutoHideProperty, autoHide);
        }

        this.scroller = null;
        this.scrollBar = null;
        this.thumbBody = null;
        this.allowAutoHide = null;
    }

    private void RequestFrame()
    {
        if (this.frameRequested || TopLevel.GetTopLevel(this) is not { } topLevel)
        {
            return;
        }

        this.frameRequested = true;
        topLevel.RequestAnimationFrame(_ =>
        {
            this.frameRequested = false;
            if (this.IsActive)
            {
                this.Update();
                this.RequestFrame();
            }
        });
    }

    private void Update()
    {
        var now = this.clock.Elapsed;
        if (this.scroller is not { } target || this.pulse.IsDoneAt(now) || !target.IsAttachedToVisualTree())
        {
            this.Clear();
            return;
        }

        var current = this.pulse.StrengthAt(now);

        // Under reduced motion the glow is a still color change: on at full strength, then off.
        this.strength = this.animate ? current : (current > 0 ? 1 : 0);
        this.direction = this.pulse.Direction;
        var atBottom = this.direction > 0;

        if (this.animate && this.thumbBody is { } squashed && squashed.Bounds.Height > 0)
        {
            if (this.squash is null)
            {
                // Set once and then changed in place: each value set at animation priority stays until disposed.
                this.squash = new ScaleTransform();
                this.squashHandle = squashed.SetValue(RenderTransformProperty, this.squash, BindingPriority.Animation);
            }

            if (this.originHandle is null || this.originDirection != this.direction)
            {
                this.originHandle?.Dispose();
                this.originDirection = this.direction;
                this.originHandle = squashed.SetValue(RenderTransformOriginProperty, new RelativePoint(0.5, atBottom ? 1 : 0, RelativeUnit.Relative), BindingPriority.Animation);
            }

            this.squash.ScaleY = ScrollLimitPulse.ThumbScale(this.strength, squashed.Bounds.Height);
        }

        this.glow = default;
        if (this.scrollBar is { IsEffectivelyVisible: true } bar && bar.Bounds.Height > 0
            && bar.TranslatePoint(default, this) is { } barOrigin)
        {
            var width = Math.Max(bar.Bounds.Width, MinGlowWidth);
            var length = Math.Min(GlowLength, bar.Bounds.Height * 0.35);
            var left = barOrigin.X + bar.Bounds.Width - width;
            var top = atBottom ? barOrigin.Y + bar.Bounds.Height - length : barOrigin.Y;
            this.glow = new Rect(left, top, width, length);
        }
        else if (target.TranslatePoint(default, this) is { } origin)
        {
            var length = Math.Min(EdgeGlowLength, target.Bounds.Height * 0.25);
            var top = atBottom ? origin.Y + target.Bounds.Height - length : origin.Y;
            this.glow = new Rect(origin.X, top, target.Bounds.Width, length);
        }

        this.InvalidateVisual();
    }
}
