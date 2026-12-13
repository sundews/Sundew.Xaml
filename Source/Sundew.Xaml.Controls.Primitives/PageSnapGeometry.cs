// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageSnapGeometry.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;
using System.Collections.Generic;

/// <summary>
/// The snap geometry of a vertical stack of pages, expressed as vertical scroll offsets.
/// </summary>
/// <remarks>
/// <para>
/// Each page has a <em>snap zone</em> <c>[Start, End]</c>. <c>Start</c> is the offset at which the page's top sits
/// <see cref="Inset"/> below the top of the viewport. For a page that fits in the viewport, <c>End == Start</c>. For a
/// page taller than the viewport, <c>End</c> is the offset at which the page's bottom sits <see cref="Inset"/> above
/// the bottom of the viewport, and every offset inside the zone is a resting position, so the page can be read from
/// top to bottom.
/// </para>
/// <para>Offsets between zones are never resting positions: scrolling always settles inside a zone.</para>
/// </remarks>
public sealed class PageSnapGeometry
{
    /// <summary>
    /// The tolerance, in device independent units, when comparing offsets.
    /// </summary>
    public const double Epsilon = 0.5;

    private readonly double[] tops;
    private readonly double[] heights;
    private readonly double[] starts;
    private readonly double[] ends;

    /// <summary>
    /// Initializes a new instance of the <see cref="PageSnapGeometry"/> class.
    /// </summary>
    /// <param name="tops">The top of each page, in content coordinates, ascending.</param>
    /// <param name="heights">The height of each page.</param>
    /// <param name="viewportHeight">The height of the viewport.</param>
    /// <param name="maxOffset">The largest valid scroll offset, the extent less the viewport.</param>
    /// <param name="inset">The gap kept between a snapped page edge and the viewport edge.</param>
    public PageSnapGeometry(IReadOnlyList<double> tops, IReadOnlyList<double> heights, double viewportHeight, double maxOffset, double inset)
    {
        if (tops.Count != heights.Count)
        {
            throw new ArgumentException("Every page needs a top and a height.", nameof(heights));
        }

        this.tops = PageMath.ToArray(tops);
        this.heights = PageMath.ToArray(heights);
        this.ViewportHeight = Math.Max(0, viewportHeight);
        this.MaxOffset = Math.Max(0, maxOffset);
        this.Inset = Math.Max(0, inset);

        this.starts = new double[this.tops.Length];
        this.ends = new double[this.tops.Length];
        for (var i = 0; i < this.tops.Length; i++)
        {
            var start = this.Clamp(this.tops[i] - this.Inset);
            var bottomAligned = this.tops[i] + this.heights[i] + this.Inset - this.ViewportHeight;
            this.starts[i] = start;
            this.ends[i] = Math.Max(start, this.Clamp(bottomAligned));
        }
    }

    /// <summary>
    /// Gets the number of pages.
    /// </summary>
    public int Count => this.tops.Length;

    /// <summary>
    /// Gets the height of the viewport.
    /// </summary>
    public double ViewportHeight { get; }

    /// <summary>
    /// Gets the largest valid scroll offset.
    /// </summary>
    public double MaxOffset { get; }

    /// <summary>
    /// Gets the gap kept between a snapped page edge and the viewport edge.
    /// </summary>
    public double Inset { get; }

    /// <summary>
    /// Gets the first resting offset of a page.
    /// </summary>
    /// <param name="index">The page index.</param>
    /// <returns>The offset at which the page's top sits <see cref="Inset"/> below the top of the viewport.</returns>
    public double StartOf(int index) => this.starts[index];

    /// <summary>
    /// Gets the last resting offset of a page, which is its start unless the page is taller than the viewport.
    /// </summary>
    /// <param name="index">The page index.</param>
    /// <returns>The last resting offset.</returns>
    public double EndOf(int index) => this.ends[index];

    /// <summary>
    /// Gets the top of a page in content coordinates.
    /// </summary>
    /// <param name="index">The page index.</param>
    /// <returns>The top.</returns>
    public double TopOf(int index) => this.tops[index];

    /// <summary>
    /// Gets the height of a page.
    /// </summary>
    /// <param name="index">The page index.</param>
    /// <returns>The height.</returns>
    public double HeightOf(int index) => this.heights[index];

    /// <summary>
    /// Gets a value indicating whether the page is taller than the viewport, so that it scrolls freely inside its zone.
    /// </summary>
    /// <param name="index">The page index.</param>
    /// <returns><c>true</c> if the page is oversized.</returns>
    public bool IsOversized(int index) => this.ends[index] - this.starts[index] > Epsilon;

    /// <summary>
    /// Gets the index of the page whose zone contains <paramref name="offset"/>.
    /// </summary>
    /// <param name="offset">The scroll offset.</param>
    /// <returns>The page index, or -1 if the offset lies between zones.</returns>
    public int ZoneAt(double offset)
    {
        // Several zones can coincide when offsets are clamped, near the end say: prefer the last one whose start is
        // not after the offset, so that the result is stable.
        for (var i = this.starts.Length - 1; i >= 0; i--)
        {
            if (offset >= this.starts[i] - Epsilon && offset <= this.ends[i] + Epsilon)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Gets the page the user is looking at: the page whose zone contains the offset, otherwise the page under a
    /// probe line a third of the way down the viewport.
    /// </summary>
    /// <param name="offset">The scroll offset.</param>
    /// <returns>The page index, or -1 if there are no pages.</returns>
    public int ActiveIndexAt(double offset)
    {
        if (this.Count == 0)
        {
            return -1;
        }

        var zone = this.ZoneAt(offset);
        if (zone >= 0)
        {
            return zone;
        }

        var probe = offset + (this.ViewportHeight / 3);
        var index = 0;
        for (var i = 1; i < this.tops.Length; i++)
        {
            // A page owns the space from halfway through the gap above it.
            var boundary = (this.tops[i - 1] + this.heights[i - 1] + this.tops[i]) / 2;
            if (probe >= boundary)
            {
                index = i;
            }
        }

        return index;
    }

    /// <summary>
    /// Gets the resting position closest to <paramref name="offset"/>.
    /// </summary>
    /// <param name="offset">The scroll offset.</param>
    /// <returns>The nearest resting offset.</returns>
    public double Nearest(double offset)
    {
        if (this.Count == 0)
        {
            return this.Clamp(offset);
        }

        offset = this.Clamp(offset);
        if (this.ZoneAt(offset) >= 0)
        {
            return offset;
        }

        var best = this.starts[0];
        for (var i = 0; i < this.Count; i++)
        {
            if (Math.Abs(this.starts[i] - offset) < Math.Abs(best - offset))
            {
                best = this.starts[i];
            }

            if (Math.Abs(this.ends[i] - offset) < Math.Abs(best - offset))
            {
                best = this.ends[i];
            }
        }

        return best;
    }

    /// <summary>
    /// Gets the resting position after one step down. Inside an oversized page this moves by at most
    /// <paramref name="step"/> toward the end of the page; otherwise it moves to the next page.
    /// </summary>
    /// <param name="offset">The scroll offset to step from.</param>
    /// <param name="step">The largest distance to move inside an oversized page.</param>
    /// <returns>The next resting offset.</returns>
    public double Next(double offset, double step)
    {
        if (this.Count == 0)
        {
            return this.Clamp(offset);
        }

        // The page whose zone starts at or above the offset.
        var current = this.LastStartAtOrBefore(offset);
        if (current < 0)
        {
            return this.starts[0];
        }

        if (offset < this.ends[current] - Epsilon)
        {
            return Math.Min(offset + step, this.ends[current]);
        }

        for (var i = current + 1; i < this.Count; i++)
        {
            if (this.starts[i] > offset + Epsilon)
            {
                return this.starts[i];
            }
        }

        return this.Clamp(offset);
    }

    /// <summary>
    /// Gets the resting position after one step up. Inside an oversized page this moves by at most
    /// <paramref name="step"/> toward the start of the page; entering an oversized page from below shows its end
    /// first; otherwise it moves to the previous page.
    /// </summary>
    /// <param name="offset">The scroll offset to step from.</param>
    /// <param name="step">The largest distance to move inside an oversized page.</param>
    /// <returns>The previous resting offset.</returns>
    public double Previous(double offset, double step)
    {
        if (this.Count == 0)
        {
            return this.Clamp(offset);
        }

        // The page whose zone starts strictly above the offset.
        var previous = -1;
        for (var i = 0; i < this.Count; i++)
        {
            if (this.starts[i] < offset - Epsilon)
            {
                previous = i;
            }
        }

        if (previous < 0)
        {
            return this.starts[0];
        }

        if (offset > this.ends[previous] + Epsilon)
        {
            return this.ends[previous];
        }

        return Math.Max(offset - step, this.starts[previous]);
    }

    /// <summary>
    /// Gets a value indicating whether two geometries differ in any page, the viewport or the largest offset.
    /// </summary>
    /// <param name="other">The geometry to compare with.</param>
    /// <returns><c>true</c> if the layout differs.</returns>
    public bool LayoutDiffers(PageSnapGeometry other)
    {
        if (this.Count != other.Count
            || Math.Abs(this.ViewportHeight - other.ViewportHeight) > Epsilon
            || Math.Abs(this.MaxOffset - other.MaxOffset) > Epsilon)
        {
            return true;
        }

        for (var i = 0; i < this.Count; i++)
        {
            if (Math.Abs(this.TopOf(i) - other.TopOf(i)) > Epsilon
                || Math.Abs(this.HeightOf(i) - other.HeightOf(i)) > Epsilon)
            {
                return true;
            }
        }

        return false;
    }

    private int LastStartAtOrBefore(double offset)
    {
        var result = -1;
        for (var i = 0; i < this.Count; i++)
        {
            if (this.starts[i] <= offset + Epsilon)
            {
                result = i;
            }
        }

        return result;
    }

    private double Clamp(double offset) => PageMath.Clamp(offset, 0, this.MaxOffset);
}
