// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HistoryEntries.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Internal;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// What each entry in the history of the browser showed, as the keys of <see cref="VisibleEntries"/>. An entry of an earlier session is <c>null</c>, and only its address is known.
/// </summary>
internal sealed class HistoryEntries
{
    private const char Separator = '|';
    private readonly List<string?> entries;

    private HistoryEntries(List<string?> entries, int position)
    {
        this.entries = entries;
        this.MoveTo(position);
    }

    /// <summary>
    /// Gets where the browser is, or is about to be.
    /// </summary>
    public int Position { get; private set; }

    /// <summary>
    /// Gets or sets what the current entry shows.
    /// </summary>
    public string? Current
    {
        get => this.entries[this.Position];
        set => this.entries[this.Position] = value;
    }

    public static HistoryEntries Create(int position)
    {
        return new HistoryEntries(new List<string?>(), position);
    }

    public static HistoryEntries Parse(string text, int position)
    {
        return new HistoryEntries(text.Split(Separator).Select(x => x.Length == 0 ? null : x).ToList(), position);
    }

    public void MoveTo(int position)
    {
        while (this.entries.Count <= position)
        {
            this.entries.Add(null);
        }

        this.Position = position;
    }

    /// <summary>
    /// Adds an entry after the current one. The browser drops the ones that were there.
    /// </summary>
    /// <param name="keys">What the entry shows.</param>
    public void Push(string? keys)
    {
        this.entries.RemoveRange(this.Position + 1, this.entries.Count - this.Position - 1);
        this.entries.Add(keys);
        this.Position++;
    }

    /// <summary>
    /// Leaves only the address of the entries that showed something that is gone, so they are opened as links.
    /// </summary>
    /// <param name="keys">What they showed.</param>
    public void Forget(string keys)
    {
        for (var position = 0; position < this.entries.Count; position++)
        {
            if (this.entries[position] == keys)
            {
                this.entries[position] = null;
            }
        }
    }

    /// <summary>
    /// Finds the nearest entry, and of two the earlier one.
    /// </summary>
    /// <param name="predicate">Whether the entry fits.</param>
    /// <returns>The position, or <c>null</c>.</returns>
    public int? Find(Func<string, bool> predicate)
    {
        for (var distance = 0; distance < this.entries.Count; distance++)
        {
            foreach (var position in new[] { this.Position - distance, this.Position + distance })
            {
                if (position >= 0 && position < this.entries.Count && this.entries[position] is { } keys && predicate(keys))
                {
                    return position;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the first of the entries without a gap before the current one that belong to this session.
    /// </summary>
    /// <returns>The position.</returns>
    public int FindStart()
    {
        var position = this.Position;
        while (position > 0 && this.entries[position - 1] != null)
        {
            position--;
        }

        return position;
    }

    public override string ToString() => string.Join(Separator, this.entries);
}
