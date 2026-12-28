// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageCache.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sundew.Navigation.Internal;

/// <summary>
/// Keeps the pages of recent entries, so they do not have to be created again when they are gone back or forward to.
/// The state of a page is captured when it is left, whether the page is kept or not, so the cache only saves time.
/// </summary>
public sealed class PageCache : INotifyPropertyChanged
{
    private const int DesktopDefault = 10;
    private readonly List<HistoryEntry> entries = new();

    internal PageCache(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        this.Capacity = capacity;
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets the capacity that fits the platform: no pages on Android and iOS, 10 elsewhere.
    /// </summary>
    public static int PlatformDefault => OperatingSystem.IsAndroid() || (OperatingSystem.IsIOS() && !OperatingSystem.IsMacCatalyst()) ? 0 : DesktopDefault;

    /// <summary>
    /// Gets or sets how many pages are kept besides the current one: 0 keeps none and <see cref="int.MaxValue"/> keeps all.
    /// The pages left the longest time ago go first. Lowering the capacity takes effect at once.
    /// </summary>
    public int Capacity
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            if (field == value)
            {
                return;
            }

            field = value;
            this.Trim();
            this.OnPropertyChanged();
        }
    }

    /// <summary>
    /// Gets how many pages are kept, including those of <see cref="RouteCaching.KeepAlive"/> routes and those that wait for a result.
    /// </summary>
    public int Count => this.entries.Count;

    internal void Add(HistoryEntry entry)
    {
        this.entries.Add(entry);
        this.OnPropertyChanged(nameof(this.Count));
    }

    internal void Remove(HistoryEntry entry)
    {
        if (this.entries.Remove(entry))
        {
            this.OnPropertyChanged(nameof(this.Count));
        }
    }

    internal void Trim()
    {
        var kept = 0;
        for (var index = this.entries.Count - 1; index >= 0; index--)
        {
            var entry = this.entries[index];
            if (entry.Page is not { } page)
            {
                this.entries.RemoveAt(index);
                continue;
            }

            if (entry.Route.Caching == RouteCaching.KeepAlive || entry.IsAwaitingResult)
            {
                continue;
            }

            if (entry.Route.Caching == RouteCaching.Default && kept < this.Capacity)
            {
                kept++;
                continue;
            }

            this.entries.RemoveAt(index);
            entry.Page = null;
            page.Discard();
        }

        this.OnPropertyChanged(nameof(this.Count));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
