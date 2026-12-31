// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BrowserTab.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Development.Tests;

using System.Collections.Generic;

/// <summary>
/// What a tab of a browser keeps when its document is loaded again.
/// </summary>
public sealed class BrowserTab
{
    public BrowserTab(string uri)
    {
        this.Entries.Add((uri, null));
    }

    public List<(string Uri, string? State)> Entries { get; } = new();

    public int Position { get; set; }

    public Dictionary<string, string> SessionStorage { get; } = new();

    public Dictionary<string, string> LocalStorage { get; } = new();

    public (string Uri, string? State) Current => this.Entries[this.Position];
}
