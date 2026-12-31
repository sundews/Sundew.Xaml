// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BrowserHistory.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor;

using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Sundew.Base.Identification;
using Sundew.Navigation.Blazor.Internal;
using BrowserNavigationOptions = Microsoft.AspNetCore.Components.NavigationOptions;
using NavigationOptions = Sundew.Navigation.NavigationOptions;

/// <summary>
/// Keeps the address and the history of the browser in step with the navigators of a session.
/// </summary>
/// <remarks>
/// The navigators own the history. Each page that is opened becomes an entry of the browser with the route as its address, and the back and forward buttons of the browser
/// move the navigators. An address that is opened, pasted or clicked is navigated along as a route. This takes the place of the <c>Router</c> of Blazor.
/// The session is saved after each navigation and when the tab is hidden or closed.
/// Register it as scoped, as the session is.
/// </remarks>
public sealed partial class BrowserHistory : IAsyncDisposable
{
    private const char StateSeparator = ':';
    private static readonly TimeSpan LongestArrival = TimeSpan.FromSeconds(3);

    private readonly NavigationManager navigationManager;
    private readonly INavigationInterception navigationInterception;
    private readonly ILogger<BrowserHistory> logger;
    private readonly NavigationModule module;
    private readonly DotNetObjectReference<BrowserCallbacks> callbacks;
    private Func<NavigationOptions, ValueTask<NavigationResult>>? start;
    private Func<bool>? isStartShown;
    private BrowserConnection? connection;
    private HistoryEntries? entries;
    private string tag = string.Empty;
    private int browserPosition;
    private (int Position, TaskCompletionSource Completion)? expected;
    private Task queue = Task.CompletedTask;
    private bool isFollowing;

    /// <summary>
    /// Initializes a new instance of the <see cref="BrowserHistory"/> class.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="navigationManager">The navigation manager.</param>
    /// <param name="navigationInterception">Lets links be opened inside the app.</param>
    /// <param name="jsRuntime">The JavaScript runtime.</param>
    /// <param name="logger">Gets errors that nobody is there to handle, such as while saving.</param>
    public BrowserHistory(NavigationSession session, NavigationManager navigationManager, INavigationInterception navigationInterception, IJSRuntime jsRuntime, ILogger<BrowserHistory> logger)
    {
        this.Session = session;
        this.navigationManager = navigationManager;
        this.navigationInterception = navigationInterception;
        this.logger = logger;
        this.module = new NavigationModule(jsRuntime);
        this.callbacks = DotNetObjectReference.Create(new BrowserCallbacks(this.SaveAsync));
    }

    /// <summary>
    /// Occurs when an address leads to no page, because there is no such route or its parameters cannot be read. The app stays where it is, or shows the start page if it was opened with the address.
    /// </summary>
    public event EventHandler<LinkFailedEventArgs>? LinkFailed;

    /// <summary>
    /// Gets the session.
    /// </summary>
    public NavigationSession Session { get; }

    /// <summary>
    /// Restores the saved session and opens the address of the browser. Without either the start page is shown. Call this once, when the app starts, instead of the method of the session.
    /// </summary>
    /// <typeparam name="TStart">The type of the view model of the start page, which the address of the app without a route leads to.</typeparam>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome.</returns>
    public ValueTask<RestoreResult> RestoreAsync<TStart>(CancellationToken cancellationToken = default)
        where TStart : IRoutable
    {
        return this.RestoreAsync(
            options => this.Session.Navigator.NavigateAsync<TStart>(options),
            () => VisibleEntries.IsShown<TStart>(this.Session, null),
            () => this.Session.RestoreAsync<TStart>(cancellationToken),
            cancellationToken);
    }

    /// <summary>
    /// Restores the saved session and opens the address of the browser. Without either the start page is shown. Call this once, when the app starts, instead of the method of the session.
    /// </summary>
    /// <typeparam name="TStart">The type of the view model of the start page, which the address of the app without a route leads to.</typeparam>
    /// <typeparam name="TParameters">The type of the parameters of the start page.</typeparam>
    /// <param name="parameters">The parameters of the start page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome.</returns>
    public ValueTask<RestoreResult> RestoreAsync<TStart, TParameters>(TParameters parameters, CancellationToken cancellationToken = default)
        where TStart : IRoutable<TParameters>
        where TParameters : IValueIdentifiable<TParameters>
    {
        return this.RestoreAsync(
            options => this.Session.Navigator.NavigateAsync<TStart, TParameters>(parameters, options),
            () => VisibleEntries.IsShown<TStart>(this.Session, parameters.GetId(ValueIdOptions.InvariantWithoutTypeMetadata)),
            () => this.Session.RestoreAsync<TStart, TParameters>(parameters, cancellationToken),
            cancellationToken);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (this.entries != null)
        {
            this.entries = null;
            this.Session.PropertyChanged -= this.OnSessionPropertyChanged;
            this.navigationManager.LocationChanged -= this.OnLocationChanged;
            await this.SaveAsync();
        }

        if (this.connection != null)
        {
            await this.connection.DisposeAsync();
        }

        await this.module.DisposeAsync();
        this.callbacks.Dispose();
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The navigation session could not be saved.")]
    private static partial void LogNotSaved(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "The history of the browser could not follow the navigation.")]
    private static partial void LogNotFollowed(ILogger logger, Exception exception);

    private async ValueTask<RestoreResult> RestoreAsync(Func<NavigationOptions, ValueTask<NavigationResult>> newStart, Func<bool> newIsStartShown, Func<ValueTask<RestoreResult>> restore, CancellationToken cancellationToken)
    {
        if (this.start != null)
        {
            throw new InvalidOperationException("The history of the browser is only restored once.");
        }

        this.start = newStart;
        this.isStartShown = newIsStartShown;
        var uri = this.navigationManager.Uri;
        var isRoute = this.TryGetRoute(uri, out var route);
        if (!await this.ConnectAsync())
        {
            // The page is rendered on a server before there is a browser, and what that has saved comes later.
            var shown = route == null ? await newStart(default) : await this.Session.Navigator.NavigateAsync(route, default, cancellationToken);
            return new RestoreResult.Started(this.Session.Navigator.Current == null ? await newStart(default) : shown);
        }

        var (stateTag, position) = ParseState(await this.connection!.GetStateAsync()) is { } state ? (state.Tag, state.Position) : ((string?)null, 0);
        var savedEntries = stateTag != null && await this.connection.GetEntriesAsync(stateTag) is { } text ? HistoryEntries.Parse(text, position) : null;
        var result = route == null ? await restore() : await this.Session.RestoreAsync(route, cancellationToken);
        var linkResult = (NavigationResult?)null;
        if (this.Session.Navigator.Current == null)
        {
            linkResult = result switch
            {
                RestoreResult.Started started => started.Result,
                RestoreResult.Recovered recovered => recovered.Result,
                RestoreResult.Restored => null,
            };
            result = new RestoreResult.Started(await newStart(default));
            savedEntries = null;
        }
        else if (result is not RestoreResult.Restored)
        {
            savedEntries = null;
        }
        else if (route != null)
        {
            if (savedEntries?.Current is { } keys)
            {
                // The browser can come back to another entry than the one it left the app from.
                await VisibleEntries.ShowAsync(this.Session, keys);
            }

            if (!VisibleEntries.IsShown(this.Session, route))
            {
                // The app was opened with a link, and the session is what one can go back to.
                savedEntries = null;
                linkResult = await this.Session.Navigator.NavigateAsync(route, default, cancellationToken);
            }
        }

        this.tag = stateTag ?? Guid.NewGuid().ToString("N")[..8];
        this.entries = savedEntries ?? HistoryEntries.Create(position);
        this.entries.Current = VisibleEntries.GetKeys(this.Session);
        this.browserPosition = position;
        this.Session.PropertyChanged += this.OnSessionPropertyChanged;
        this.navigationManager.LocationChanged += this.OnLocationChanged;
        await this.navigationInterception.EnableNavigationInterceptionAsync();
        await this.EnqueueAsync(() => this.CarryOutAsync(new HistoryChange(position, HistoryWrite.Replace, this.GetUri(), Scrolling.Restore)));
        if (!isRoute || linkResult is NavigationResult.UnknownRoute or NavigationResult.InvalidParameters)
        {
            this.LinkFailed?.Invoke(this, new LinkFailedEventArgs(uri, linkResult));
        }

        return result;
    }

    private static (string Tag, int Position)? ParseState(string? state)
    {
        return state?.Split(StateSeparator) is [var tag, var text] && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var position) ? (tag, position) : null;
    }

    private async ValueTask<bool> ConnectAsync()
    {
        try
        {
            this.connection = await this.module.ConnectAsync(this.callbacks);
            return true;
        }
        catch (InvalidOperationException)
        {
            // This is how Blazor says that there is no browser yet.
            return false;
        }
    }

    private bool TryGetRoute(string uri, out IdRoute? route)
    {
        route = null;
        var path = this.navigationManager.ToBaseRelativePath(uri);
        return path.Length == 0 || path[0] is '?' or '#'
            || IdRoute.From(new Uri("/" + path, UriKind.Relative), CultureInfo.InvariantCulture).TryGet(out route, out _);
    }

    private string GetUri()
    {
        return this.navigationManager.BaseUri + VisibleEntries.GetRoute(this.Session).ToUri(null, null).OriginalString.TrimStart('/');
    }

    private async void OnSessionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (this.isFollowing || this.entries == null || this.GetChange(this.entries) is not { } change)
        {
            return;
        }

        try
        {
            await this.EnqueueAsync(() => this.CarryOutAsync(change));
        }
        catch (Exception exception) when (exception is JSDisconnectedException or OperationCanceledException)
        {
            // The tab is gone.
        }
        catch (Exception exception)
        {
            LogNotFollowed(this.logger, exception);
        }
    }

    // An error in the app while the browser goes back is not handled here, so Blazor treats it like one in an event handler.
    private async void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        var state = ParseState(e.HistoryEntryState);
        var position = state?.Tag == this.tag ? state.Value.Position : (int?)null;
        if (this.expected is { } arrival && arrival.Position == position)
        {
            this.expected = null;
            this.browserPosition = arrival.Position;
            arrival.Completion.SetResult();
            return;
        }

        await this.EnqueueAsync(() => this.FollowAsync(e.Location, position, e.IsNavigationIntercepted));
    }

    private Task EnqueueAsync(Func<Task> action)
    {
        var task = RunAsync(this.queue);
        this.queue = task;
        return task;

        async Task RunAsync(Task previous)
        {
            await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
            await action();
        }
    }

    /// <summary>
    /// Finds out what the browser has to do after the navigators have changed. The entries are changed at once, and the browser follows.
    /// </summary>
    private HistoryChange? GetChange(HistoryEntries historyEntries)
    {
        var keys = VisibleEntries.GetKeys(this.Session);
        var previousKeys = historyEntries.Current;
        if (keys.Length == 0 || keys == previousKeys)
        {
            return null;
        }

        var uri = this.GetUri();
        var outermostKey = VisibleEntries.GetOutermostKey(keys);
        var isSamePage = previousKeys != null && VisibleEntries.GetOutermostKey(previousKeys) == outermostKey;
        if (historyEntries.Find(x => x == keys) is { } samePosition)
        {
            historyEntries.MoveTo(samePosition);
            return new HistoryChange(samePosition, HistoryWrite.None, uri, Scrolling.Restore);
        }

        if (previousKeys != null && VisibleEntries.IsOpened(this.Session, previousKeys))
        {
            var position = historyEntries.Position;
            historyEntries.Push(keys);
            return new HistoryChange(position, HistoryWrite.Push, uri, VisibleEntries.HasDialog(this.Session) ? Scrolling.Stay : Scrolling.Top);
        }

        var scrolling = isSamePage ? Scrolling.Stay : Scrolling.Top;
        if (!isSamePage && historyEntries.Find(x => VisibleEntries.GetOutermostKey(x) == outermostKey) is { } pagePosition)
        {
            // The page is back, but something in it is not as it was.
            historyEntries.MoveTo(pagePosition);
            scrolling = Scrolling.Restore;
        }
        else if (!this.Session.CanGoBack)
        {
            // The history was cleared, so the back button should leave the app and not find what was there before.
            historyEntries.MoveTo(historyEntries.FindStart());
        }

        historyEntries.Current = keys;
        return new HistoryChange(historyEntries.Position, HistoryWrite.Replace, uri, scrolling);
    }

    private async Task CarryOutAsync(HistoryChange change)
    {
        if (this.connection == null || this.entries == null)
        {
            return;
        }

        if (change.Position != this.browserPosition)
        {
            var delta = change.Position - this.browserPosition;
            await this.ArriveAsync(change.Position, () => this.connection.GoAsync(delta));
        }

        if (change.Write != HistoryWrite.None)
        {
            var position = change.Write == HistoryWrite.Push ? change.Position + 1 : change.Position;
            var options = new BrowserNavigationOptions
            {
                ReplaceHistoryEntry = change.Write == HistoryWrite.Replace,
                HistoryEntryState = this.tag + StateSeparator + position.ToString(CultureInfo.InvariantCulture),
            };
            await this.ArriveAsync(
                position,
                () =>
                {
                    this.navigationManager.NavigateTo(change.Uri, options);
                    return ValueTask.CompletedTask;
                });
        }

        await this.connection.ScrollAsync(change.Scrolling);
        if (this.entries != null)
        {
            await this.connection.SetEntriesAsync(this.tag, this.entries.ToString());
            await this.SaveAsync();
        }
    }

    /// <summary>
    /// Waits until the browser is there, since the next step depends on where it is.
    /// </summary>
    private async Task ArriveAsync(int position, Func<ValueTask> move)
    {
        var completion = new TaskCompletionSource();
        this.expected = (position, completion);
        await move();
        try
        {
            await completion.Task.WaitAsync(LongestArrival);
        }
        catch (TimeoutException)
        {
            // The browser did not move, for example because it has left the app meanwhile.
            this.expected = null;
        }
    }

    /// <summary>
    /// Moves the navigators after the browser has moved.
    /// </summary>
    private async Task FollowAsync(string uri, int? position, bool isIntercepted)
    {
        if (this.entries is not { } historyEntries)
        {
            return;
        }

        var from = historyEntries.Position;
        var keysBefore = VisibleEntries.GetKeys(this.Session);
        if (position is { } knownPosition)
        {
            historyEntries.MoveTo(knownPosition);
        }
        else
        {
            // Only a new entry has nothing written on it yet.
            historyEntries.Push(null);
        }

        this.browserPosition = historyEntries.Position;
        var isBack = this.browserPosition < from;
        var outcome = LinkOutcome.Followed;
        var isStaying = false;
        var isLink = historyEntries.Current == null;
        this.isFollowing = true;
        try
        {
            if (historyEntries.Current is not { } keys)
            {
                outcome = await this.OpenAsync(uri, isBack ? NavigationOptions.ReplaceCurrent : default, isIntercepted);
                isStaying = isBack && outcome == LinkOutcome.AlreadyShown;
                if (isBack && outcome == LinkOutcome.Followed && VisibleEntries.GetKeys(this.Session) != keysBefore)
                {
                    // The page took the place of the one that was shown, whose entry is now in front of it.
                    historyEntries.Forget(keysBefore);
                }
            }
            else if (keys != keysBefore && await VisibleEntries.ShowAsync(this.Session, keys) && isBack && VisibleEntries.GetKeys(this.Session) == keysBefore)
            {
                // What was shown there is out of sight or gone, for example in another tab of the page. Back still goes back, the innermost page first.
                isStaying = !await this.Session.GoBackAsync();
            }
        }
        finally
        {
            this.isFollowing = false;
            if (outcome != LinkOutcome.LeftToServer)
            {
                await this.CarryOutAsync(this.Settle(historyEntries, isStaying, isLink && outcome == LinkOutcome.Followed));
            }
        }
    }

    /// <summary>
    /// Brings the browser to the entry that shows what is shown, which is another one than it went to if a page refused to be left.
    /// </summary>
    private HistoryChange Settle(HistoryEntries historyEntries, bool isStaying, bool isNewPage)
    {
        var keys = VisibleEntries.GetKeys(this.Session);
        var uri = this.GetUri();
        if (!isStaying && historyEntries.Find(x => x == keys) is { } position)
        {
            historyEntries.MoveTo(position);
            return new HistoryChange(position, HistoryWrite.None, uri, Scrolling.Restore);
        }

        historyEntries.Current = keys;
        return new HistoryChange(historyEntries.Position, HistoryWrite.Replace, uri, isNewPage ? Scrolling.Top : Scrolling.Restore);
    }

    private async ValueTask<LinkOutcome> OpenAsync(string uri, NavigationOptions options, bool isIntercepted)
    {
        NavigationResult? result = null;
        if (this.TryGetRoute(uri, out var route))
        {
            if (route == null ? this.isStartShown!() : VisibleEntries.IsShown(this.Session, route))
            {
                return LinkOutcome.AlreadyShown;
            }

            result = await (route == null ? this.start!(options) : this.Session.Navigator.NavigateAsync(route, options));
            if (result is not (NavigationResult.UnknownRoute or NavigationResult.InvalidParameters))
            {
                return LinkOutcome.Followed;
            }
        }

        if (isIntercepted && result is null or NavigationResult.UnknownRoute)
        {
            // A link to something else at this address, such as a file, which only the server knows. The Router of Blazor does the same.
            this.navigationManager.NavigateTo(uri, new BrowserNavigationOptions { ForceLoad = true, ReplaceHistoryEntry = true });
            return LinkOutcome.LeftToServer;
        }

        this.LinkFailed?.Invoke(this, new LinkFailedEventArgs(uri, result));
        return LinkOutcome.Failed;
    }

    private async Task SaveAsync()
    {
        try
        {
            await this.Session.SaveAsync();
        }
        catch (Exception exception) when (exception is JSDisconnectedException or OperationCanceledException)
        {
            // The tab is gone.
        }
        catch (Exception exception)
        {
            LogNotSaved(this.logger, exception);
        }
    }
}
