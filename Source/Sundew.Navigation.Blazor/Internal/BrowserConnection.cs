// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BrowserConnection.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Internal;

using System;
using System.Threading.Tasks;
using Microsoft.JSInterop;

/// <summary>
/// The history of the browser, as far as Blazor does not cover it.
/// </summary>
/// <param name="handle">What the script has returned.</param>
internal sealed class BrowserConnection(IJSObjectReference handle) : IAsyncDisposable
{
    public ValueTask<string> GetStateAsync() => handle.InvokeAsync<string>("getState");

    public ValueTask<string?> GetEntriesAsync(string tag) => handle.InvokeAsync<string?>("getEntries", tag);

    public ValueTask SetEntriesAsync(string tag, string entries) => handle.InvokeVoidAsync("setEntries", tag, entries);

    public ValueTask GoAsync(int delta) => handle.InvokeVoidAsync("go", delta);

    public ValueTask ScrollAsync(Scrolling scrolling) => scrolling == Scrolling.Stay ? handle.InvokeVoidAsync("keepScroll") : handle.InvokeVoidAsync("scroll", scrolling == Scrolling.Top);

    public ValueTask DisposeAsync() => NavigationModule.DisposeAsync(handle);
}
