// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageRealizationPlanner.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;
using System.Collections.Generic;

/// <summary>
/// Decides which pages have live controls: the pages within a radius of the active page, any page that intersects
/// the viewport, while the scrollbar is dragged across far pages say, and any page the caller wants to keep.
/// </summary>
public static class PageRealizationPlanner
{
    /// <summary>
    /// Plans which pages to realize.
    /// </summary>
    /// <param name="tops">The top of each page.</param>
    /// <param name="heights">The height of each page.</param>
    /// <param name="activeIndex">The active page.</param>
    /// <param name="radius">How many pages before and after the active page to realize. Any value up to
    /// <see cref="int.MaxValue"/> works; a negative one counts as none.</param>
    /// <param name="viewportTop">The scroll offset.</param>
    /// <param name="viewportHeight">The height of the viewport.</param>
    /// <param name="keep">A flag per page to realize regardless of where it is, such as the pages that are realized
    /// already when realized pages are kept, or <c>null</c> for none.</param>
    /// <returns>A flag per page; <c>true</c> means the page should be realized.</returns>
    public static bool[] Plan(
        IReadOnlyList<double> tops,
        IReadOnlyList<double> heights,
        int activeIndex,
        int radius,
        double viewportTop,
        double viewportHeight,
        IReadOnlyList<bool>? keep = null)
    {
        var count = tops.Count;
        var realize = new bool[count];
        if (count == 0)
        {
            return realize;
        }

        var active = PageMath.Clamp(activeIndex, 0, count - 1);

        // Clamp the radius to the pages there are on each side before adding it, so that a large radius such as
        // int.MaxValue cannot overflow.
        var reach = Math.Max(0, radius);
        var first = active - Math.Min(reach, active);
        var last = active + Math.Min(reach, count - 1 - active);
        for (var i = first; i <= last; i++)
        {
            realize[i] = true;
        }

        if (viewportHeight > 0)
        {
            var viewportBottom = viewportTop + viewportHeight;
            for (var i = 0; i < count; i++)
            {
                var top = tops[i];
                var bottom = top + heights[i];
                if (bottom > viewportTop && top < viewportBottom)
                {
                    realize[i] = true;
                }
            }
        }

        if (keep is not null)
        {
            for (var i = Math.Min(count, keep.Count) - 1; i >= 0; i--)
            {
                realize[i] |= keep[i];
            }
        }

        return realize;
    }
}
