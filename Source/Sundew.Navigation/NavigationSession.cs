// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationSession.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Identification;
using Sundew.Navigation.Internal;

/// <summary>
/// Owns the outermost navigator, and saves and restores the history of all navigators.
/// </summary>
public sealed class NavigationSession : INotifyPropertyChanged, IDisposable
{
    private const string RootName = "root";
    private readonly Navigator navigator;
    private readonly INavigationStore? store;
    private readonly Dictionary<InstanceId, ResultWaiter> waiters = new();
    private readonly Queue<Func<ValueTask>> presenterActions = new();
    private uint lastKey;

    internal NavigationSession(IServiceProvider services, RouteTable routes, IReadOnlyDictionary<Type, Func<IServiceProvider, object>> views, int cacheCapacity, INavigationStore? store, IDialogPresenter? dialogPresenter)
    {
        this.Services = services;
        this.Routes = routes;
        this.Views = views;
        this.CacheCapacity = cacheCapacity;
        this.store = store;
        this.DialogPresenter = dialogPresenter;
        this.navigator = new Navigator(this, RootName, cacheCapacity, null, null, true);
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets the outermost navigator.
    /// </summary>
    public INavigator Navigator => this.navigator;

    /// <summary>
    /// Gets a value indicating whether <see cref="GoBackAsync"/> has something to do. If not, a back request belongs to the platform.
    /// </summary>
    public bool CanGoBack => this.navigator.FindBackTarget() != default;

    internal IServiceProvider Services { get; }

    internal RouteTable Routes { get; }

    internal IReadOnlyDictionary<Type, Func<IServiceProvider, object>> Views { get; }

    internal int CacheCapacity { get; }

    internal IDialogPresenter? DialogPresenter { get; }

    /// <summary>
    /// Restores the saved session, or navigates to the start page if there is none. Call this once, when the app starts.
    /// </summary>
    /// <typeparam name="TStart">The type of the view model of the start page.</typeparam>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome.</returns>
    public ValueTask<RestoreResult> RestoreAsync<TStart>(CancellationToken cancellationToken = default)
        where TStart : IRoutable
    {
        return this.RestoreAsync(() => this.navigator.NavigateAsync<TStart>(default, cancellationToken), cancellationToken);
    }

    /// <summary>
    /// Restores the saved session, or navigates to the start page if there is none. Call this once, when the app starts.
    /// </summary>
    /// <typeparam name="TStart">The type of the view model of the start page.</typeparam>
    /// <typeparam name="TParameters">The type of the parameters of the start page.</typeparam>
    /// <param name="parameters">The parameters of the start page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome.</returns>
    public ValueTask<RestoreResult> RestoreAsync<TStart, TParameters>(TParameters parameters, CancellationToken cancellationToken = default)
        where TStart : IRoutable<TParameters>
        where TParameters : IValueIdentifiable<TParameters>
    {
        return this.RestoreAsync(() => this.navigator.NavigateAsync<TStart, TParameters>(parameters, default, cancellationToken), cancellationToken);
    }

    /// <summary>
    /// Restores the saved session, or navigates along a route if there is none, such as the link the app was opened with. Call this once, when the app starts.
    /// No page is shown if one of the routes is unknown or has parameters that cannot be read.
    /// </summary>
    /// <param name="route">The route.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome.</returns>
    public ValueTask<RestoreResult> RestoreAsync(IdRoute route, CancellationToken cancellationToken = default)
    {
        return this.RestoreAsync(() => this.navigator.NavigateAsync(route, default, cancellationToken), cancellationToken);
    }

    /// <summary>
    /// Saves the session. The state is captured before this returns, so a host can block on the returned task while the app closes.
    /// Does nothing without a store, or while no page is shown.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the session is saved.</returns>
    public async ValueTask SaveAsync(CancellationToken cancellationToken = default)
    {
        if (this.store == null || this.navigator.Current == null)
        {
            return;
        }

        var session = SnapshotSerializer.Serialize(new SessionSnapshot(SnapshotSerializer.Version, this.lastKey, this.navigator.Capture(true)));
        await this.store.SaveAsync(session, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Carries out the back request of the platform: the innermost navigator that can go back does so, and a dialog with nothing to go back to is closed.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><c>true</c>, if something handled the request, even if a page refused to be left, otherwise <c>false</c>.</returns>
    public async ValueTask<bool> GoBackAsync(CancellationToken cancellationToken = default)
    {
        switch (this.navigator.FindBackTarget())
        {
            case ({ } target, _):
                await target.GoBackAsync(1, cancellationToken);
                return true;
            case (_, { } dialog):
                await dialog.CloseAsync(cancellationToken);
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Releases all view models.
    /// </summary>
    public void Dispose()
    {
        this.navigator.Discard();
    }

    internal InstanceId NextKey()
    {
        return new InstanceId(++this.lastKey);
    }

    internal void AddWaiter(InstanceId entryKey, ResultWaiter waiter)
    {
        this.waiters.Add(entryKey, waiter);
    }

    internal ResultWaiter? FindWaiter(InstanceId entryKey)
    {
        return this.waiters.GetValueOrDefault(entryKey);
    }

    internal ResultWaiter? RemoveWaiter(InstanceId entryKey)
    {
        return this.waiters.Remove(entryKey, out var waiter) ? waiter : null;
    }

    internal void AddPresenterAction(Func<ValueTask> action)
    {
        this.presenterActions.Enqueue(action);
    }

    internal async ValueTask RunPresenterActionsAsync(CallbackErrors errors)
    {
        while (this.presenterActions.TryDequeue(out var action))
        {
            await errors.RunAsync(action);
        }
    }

    internal void NotifyChanged()
    {
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.CanGoBack)));
    }

    private async ValueTask<RestoreResult> RestoreAsync(Func<ValueTask<NavigationResult>> start, CancellationToken cancellationToken)
    {
        if (this.navigator.Current != null)
        {
            throw new InvalidOperationException("A session is restored before anything is navigated to.");
        }

        Exception? error = null;
        try
        {
            if (this.store != null && await this.store.LoadAsync(cancellationToken) is { } session)
            {
                if (this.navigator.Current is { } newer)
                {
                    // Something was navigated to while the session was loaded, and the newer request wins.
                    return new RestoreResult.Started(new NavigationResult.Navigated(newer));
                }

                var errors = new CallbackErrors();
                errors.Run(() => this.Restore(session, errors));
                await this.RunPresenterActionsAsync(errors);
                error = errors.First;
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            error = exception;
        }

        if (error == null && this.navigator.Current is { } current)
        {
            return new RestoreResult.Restored(current);
        }

        // An app that cannot read its session must still start, and not fail the same way every time.
        this.navigator.Reset(new CallbackErrors());
        var result = await start();
        return error == null ? new RestoreResult.Started(result) : new RestoreResult.Recovered(result, error);
    }

    private void Restore(string session, CallbackErrors errors)
    {
        var snapshot = SnapshotSerializer.Deserialize(session);
        this.lastKey = snapshot.LastKey;
        this.navigator.Restore(snapshot.Navigator, NavigationMode.Restored, errors);
    }
}
