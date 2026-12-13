// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ItemRemapper.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Runtime.CompilerServices;

/// <summary>
/// Works out where each item went when an items collection changes, so that a control can keep what it made for the
/// items that are still there.
/// </summary>
public static class ItemRemapper
{
    /// <summary>
    /// Gets the map for a single add, remove, replace or move, from the indices the change reports.
    /// </summary>
    /// <param name="e">The change.</param>
    /// <param name="oldCount">The number of items before the change.</param>
    /// <param name="newCount">The number of items after the change.</param>
    /// <returns>Each old item's new index, -1 if it is gone; or <c>null</c> when the change does not report indices, a reset say, or they do not add up.</returns>
    public static int[]? FromChange(NotifyCollectionChangedEventArgs e, int oldCount, int newCount)
    {
        var added = e.NewItems?.Count ?? 0;
        var removed = e.OldItems?.Count ?? 0;
        var map = new int[oldCount];
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add when e.NewStartingIndex >= 0 && e.NewStartingIndex <= oldCount && newCount == oldCount + added:
                for (var i = 0; i < oldCount; i++)
                {
                    map[i] = i < e.NewStartingIndex ? i : i + added;
                }

                return map;

            case NotifyCollectionChangedAction.Remove when e.OldStartingIndex >= 0 && e.OldStartingIndex + removed <= oldCount && newCount == oldCount - removed:
                for (var i = 0; i < oldCount; i++)
                {
                    map[i] = i < e.OldStartingIndex ? i : i < e.OldStartingIndex + removed ? -1 : i - removed;
                }

                return map;

            case NotifyCollectionChangedAction.Replace when e.OldStartingIndex >= 0 && e.OldStartingIndex + removed <= oldCount && added == removed && newCount == oldCount:
                for (var i = 0; i < oldCount; i++)
                {
                    map[i] = i >= e.OldStartingIndex && i < e.OldStartingIndex + removed ? -1 : i;
                }

                return map;

            case NotifyCollectionChangedAction.Move when e.OldStartingIndex >= 0 && e.NewStartingIndex >= 0 && newCount == oldCount
                && e.OldStartingIndex + removed <= oldCount && e.NewStartingIndex + removed <= oldCount:
                // Take the moved block out, then put it back in at the new index.
                var rest = Enumerable.Range(0, oldCount).Where(i => i < e.OldStartingIndex || i >= e.OldStartingIndex + removed).ToList();
                rest.InsertRange(e.NewStartingIndex, Enumerable.Range(e.OldStartingIndex, removed));
                for (var j = 0; j < rest.Count; j++)
                {
                    map[rest[j]] = j;
                }

                return map;

            default:
                return null;
        }
    }

    /// <summary>
    /// Gets, for each old item, its index in <paramref name="newItems"/>. The same object is matched first, then an
    /// equal one; among several candidates the one nearest the old index wins.
    /// </summary>
    /// <param name="oldItems">The items before.</param>
    /// <param name="newItems">The items after.</param>
    /// <returns>Each old item's new index, -1 if it is gone.</returns>
    public static int[] Map(IReadOnlyList<object?> oldItems, IReadOnlyList<object?> newItems)
    {
        var map = new int[oldItems.Count];
        for (var i = 0; i < map.Length; i++)
        {
            map[i] = -1;
        }

        var used = new bool[newItems.Count];

        // The same object.
        var byReference = new Dictionary<object, List<int>>(ReferenceComparer.Instance);
        for (var j = 0; j < newItems.Count; j++)
        {
            if (newItems[j] is { } item)
            {
                if (!byReference.TryGetValue(item, out var list))
                {
                    byReference[item] = list = new List<int>();
                }

                list.Add(j);
            }
        }

        for (var i = 0; i < oldItems.Count; i++)
        {
            if (oldItems[i] is { } item && byReference.TryGetValue(item, out var candidates))
            {
                map[i] = TakeNearest(candidates, used, i);
            }
        }

        // An equal object, boxed values and records say, for whatever is left.
        var byValue = new Dictionary<ItemKey, List<int>>();
        for (var j = 0; j < newItems.Count; j++)
        {
            if (!used[j])
            {
                var key = new ItemKey(newItems[j]);
                if (!byValue.TryGetValue(key, out var list))
                {
                    byValue[key] = list = new List<int>();
                }

                list.Add(j);
            }
        }

        for (var i = 0; i < oldItems.Count; i++)
        {
            if (map[i] < 0 && byValue.TryGetValue(new ItemKey(oldItems[i]), out var candidates))
            {
                map[i] = TakeNearest(candidates, used, i);
            }
        }

        return map;
    }

    /// <summary>
    /// Gets the new index for old index <paramref name="index"/>. When that item is gone, the first new item in its
    /// place (a replacement), else the item that moved up into its place, else the one before it.
    /// </summary>
    /// <param name="map">The map from <see cref="Map"/> or <see cref="FromChange"/>.</param>
    /// <param name="index">The old index.</param>
    /// <param name="newCount">The number of items after the change.</param>
    /// <returns>The new index, or -1 if there are no items.</returns>
    public static int Follow(int[] map, int index, int newCount)
    {
        if (newCount == 0)
        {
            return -1;
        }

        if (index >= 0 && index < map.Length && map[index] >= 0)
        {
            return map[index];
        }

        int? before = null;
        for (var k = Math.Min(index, map.Length) - 1; k >= 0; k--)
        {
            if (map[k] >= 0)
            {
                before = map[k];
                break;
            }
        }

        int? after = null;
        for (var k = Math.Max(index + 1, 0); k < map.Length; k++)
        {
            if (map[k] >= 0)
            {
                after = map[k];
                break;
            }
        }

        if (before is null && after is null)
        {
            return PageMath.Clamp(index, 0, newCount - 1);
        }

        var first = before + 1 ?? 0;
        var limit = after ?? newCount;
        return PageMath.Clamp(first < limit ? first : limit < newCount ? limit : first - 1, 0, newCount - 1);
    }

    private static int TakeNearest(List<int> candidates, bool[] used, int index)
    {
        var best = -1;
        foreach (var j in candidates)
        {
            if (!used[j] && (best < 0 || Math.Abs(j - index) < Math.Abs(best - index)))
            {
                best = j;
            }
        }

        if (best >= 0)
        {
            used[best] = true;
        }

        return best;
    }

    private readonly record struct ItemKey(object? Item);

    private sealed class ReferenceComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceComparer Instance = new();

        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);

        public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
    }
}
