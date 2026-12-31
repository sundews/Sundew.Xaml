// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Browser.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Development.Tests;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using Sundew.Navigation.Blazor.Internal;

/// <summary>
/// The document in a tab, as Blazor and the script of the package show it to the app.
/// </summary>
public sealed class Browser : NavigationManager, INavigationInterception, IJSRuntime, IJSObjectReference
{
    public const string BaseAddress = "https://shop.dk/app/";
    private readonly BrowserTab tab;
    private BrowserCallbacks? callbacks;

    public Browser(BrowserTab tab)
    {
        this.tab = tab;
        this.Initialize(BaseAddress, tab.Current.Uri);
    }

    public bool IsConnected { get; set; } = true;

    public bool IsIntercepting { get; private set; }

    public List<string> Loaded { get; } = new();

    public List<string> Scrolls { get; } = new();

    public Exception? StorageError { get; set; }

    public string Address => this.tab.Current.Uri[BaseAddress.Length..];

    /// <summary>
    /// Gets the addresses of the history with the current one in brackets.
    /// </summary>
    public string History => string.Join(" ", this.tab.Entries.Select((x, i) => i == this.tab.Position ? $"[{x.Uri[BaseAddress.Length..]}]" : x.Uri[BaseAddress.Length..]));

    public void Go(int delta)
    {
        if (this.tab.Position + delta >= 0 && this.tab.Position + delta < this.tab.Entries.Count)
        {
            this.tab.Position += delta;
            this.Arrive(false);
        }
    }

    public void ClickLink(string uri, bool isIntercepted = true)
    {
        this.Push(BaseAddress + uri, null);
        this.Arrive(isIntercepted);
    }

    public Task HideAsync() => this.callbacks!.SaveAsync();

    public Task EnableNavigationInterceptionAsync()
    {
        this.IsIntercepting = true;
        return Task.CompletedTask;
    }

    public ValueTask<TValue> InvokeAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TValue>(string identifier, object?[]? args)
    {
        if (!this.IsConnected)
        {
            throw new InvalidOperationException("JavaScript interop calls cannot be issued at this time.");
        }

        return ValueTask.FromResult((TValue)this.Invoke(identifier, args ?? [])!);
    }

    public ValueTask<TValue> InvokeAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        return this.InvokeAsync<TValue>(identifier, args);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    protected override void NavigateToCore(string uri, Microsoft.AspNetCore.Components.NavigationOptions options)
    {
        if (options.ForceLoad)
        {
            this.Loaded.Add(uri);
            return;
        }

        if (options.ReplaceHistoryEntry)
        {
            this.tab.Entries[this.tab.Position] = (uri, options.HistoryEntryState);
        }
        else
        {
            this.Push(uri, options.HistoryEntryState);
        }

        this.Arrive(false);
    }

    private object? Invoke(string identifier, object?[] args)
    {
        switch (identifier)
        {
            case "import":
                return this;
            case "connect":
                this.callbacks = ((DotNetObjectReference<BrowserCallbacks>)args[0]!).Value;
                return this;
            case "getState":
                return this.tab.Current.State ?? string.Empty;
            case "getEntries":
                return this.tab.SessionStorage.GetValueOrDefault("entries:" + args[0]);
            case "setEntries":
                this.tab.SessionStorage["entries:" + args[0]] = (string)args[1]!;
                return null;
            case "go":
                this.Go((int)args[0]!);
                return null;
            case "scroll":
                this.Scrolls.Add(true.Equals(args[0]) ? "top" : "restore");
                return null;
            case "keepScroll":
                this.Scrolls.Add("stay");
                return null;
            case "dispose":
                this.callbacks = null;
                return null;
        }

        if (this.StorageError != null)
        {
            throw this.StorageError;
        }

        var storage = identifier.StartsWith("sessionStorage", StringComparison.Ordinal) ? this.tab.SessionStorage : this.tab.LocalStorage;
        if (identifier.EndsWith("getItem", StringComparison.Ordinal))
        {
            return storage.GetValueOrDefault((string)args[0]!);
        }

        storage[(string)args[0]!] = (string)args[1]!;
        return null;
    }

    private void Push(string uri, string? state)
    {
        this.tab.Entries.RemoveRange(this.tab.Position + 1, this.tab.Entries.Count - this.tab.Position - 1);
        this.tab.Entries.Add((uri, state));
        this.tab.Position++;
    }

    private void Arrive(bool isIntercepted)
    {
        this.Uri = this.tab.Current.Uri;
        this.HistoryEntryState = this.tab.Current.State;
        this.NotifyLocationChanged(isIntercepted);
    }
}
