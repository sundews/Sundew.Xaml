// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Navigator.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Identification;

/// <summary>
/// The history is one list and an index, so moving back and forward only moves the index.
/// </summary>
internal sealed class Navigator : INavigator
{
    private readonly NavigationDialog? dialog;
    private readonly List<HistoryEntry> history = new();
    private NavigatorSnapshot? saved;
    private NavigatorStatus status;
    private CancellationTokenSource? pending;
    private int index = -1;
    private bool isChanging;

    public Navigator(NavigationSession session, string name, int cacheCapacity, NavigationDialog? dialog, NavigatorSnapshot? saved, bool isActive = false)
    {
        this.Session = session;
        this.Name = name;
        this.dialog = dialog;
        this.saved = saved;
        this.status = isActive ? NavigatorStatus.Active : NavigatorStatus.NotStarted;
        this.Cache = new PageCache(cacheCapacity);
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc/>
    public event EventHandler<NavigatedEventArgs>? Navigated;

    public string Name { get; }

    public NavigationSession Session { get; }

    public NavigationEntry? Current => this.CurrentEntry?.Entry;

    public NavigationPage? CurrentPage => this.CurrentEntry?.Page;

    public IReadOnlyList<NavigationEntry> BackStack { get; private set; } = [];

    public IReadOnlyList<NavigationEntry> ForwardStack { get; private set; } = [];

    public bool CanGoBack => this.index > 0;

    public bool CanGoForward => this.index < this.history.Count - 1;

    public bool HandlesBack
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                this.OnPropertyChanged(nameof(this.HandlesBack));
                this.Session.NotifyChanged();
            }
        }
    } = true;

    public PageCache Cache { get; }

    public bool IsAwaitingResult => this.history.Any(x => x.IsAwaitingResult);

    private HistoryEntry? CurrentEntry => this.index < 0 ? null : this.history[this.index];

    public ValueTask<NavigationResult> NavigateAsync<TViewModel>(NavigationOptions options = default, CancellationToken cancellationToken = default)
        where TViewModel : IRoutable
    {
        var route = this.Session.Routes.Get(typeof(TViewModel), null);
        return this.GoToAsync(NavigationStep.ToNew(route.CreateId(null), route, options), cancellationToken);
    }

    public ValueTask<NavigationResult> NavigateAsync<TViewModel, TParameters>(TParameters parameters, NavigationOptions options = default, CancellationToken cancellationToken = default)
        where TViewModel : IRoutable<TParameters>
        where TParameters : IValueIdentifiable<TParameters>
    {
        return this.GoToAsync(this.CreateStep<TViewModel, TParameters>(parameters, options), cancellationToken);
    }

    public ValueTask<NavigationResult> NavigateAsync(IdRoute route, NavigationOptions options = default, CancellationToken cancellationToken = default)
    {
        this.EnsureCanNavigate();
        var steps = new List<NavigationStep>();
        foreach (var id in route.Path)
        {
            if (this.Session.Routes.Find(id) is not { } knownRoute)
            {
                return ValueTask.FromResult<NavigationResult>(new NavigationResult.UnknownRoute(id));
            }

            steps.Add(NavigationStep.ToNew(id, knownRoute, default));
        }

        return steps.Count == 0
            ? throw new ArgumentException("The route is empty.", nameof(route))
            : this.FollowAsync(steps, options, cancellationToken);
    }

    public async ValueTask<NavigationResult<TResult>> NavigateForResultAsync<TViewModel, TParameters, TResult>(TParameters parameters, CancellationToken cancellationToken = default)
        where TViewModel : IRoutable<TParameters, TResult>
        where TParameters : IValueIdentifiable<TParameters>
        where TResult : IValueIdentifiable<TResult>
    {
        this.EnsureHasPage();
        var waiter = new ResultWaiter<TResult>();
        var step = this.CreateStep<TViewModel, TParameters>(parameters, default) with { Key = this.Session.NextKey(), Waiter = waiter };
        try
        {
            var result = await this.GoToAsync(step, cancellationToken);
            if (result is not NavigationResult.Navigated)
            {
                return new NavigationResult<TResult>.NotShown(result);
            }
        }
        catch
        {
            // Nobody awaits the waiter any more, so a result has to go to the result receiver.
            this.Session.RemoveWaiter(step.Key.Value);
            throw;
        }

        return await waiter.Task;
    }

    public async ValueTask<NavigationResult<TResult>> ShowDialogAsync<TViewModel, TParameters, TResult>(TParameters parameters, CancellationToken cancellationToken = default)
        where TViewModel : IRoutable<TParameters, TResult>
        where TParameters : IValueIdentifiable<TParameters>
        where TResult : IValueIdentifiable<TResult>
    {
        this.EnsureCanNavigate();
        if (this.Session.DialogPresenter == null)
        {
            throw new InvalidOperationException($"Showing a dialog takes a dialog presenter, see {nameof(NavigationBuilder)}.{nameof(NavigationBuilder.WithDialogPresenter)}.");
        }

        var page = this.EnsureHasPage();
        if (this.status != NavigatorStatus.Active)
        {
            return new NavigationResult<TResult>.NotShown(new NavigationResult.Superseded());
        }

        var waiter = new ResultWaiter<TResult>();
        var step = this.CreateStep<TViewModel, TParameters>(parameters, default) with { Key = this.Session.NextKey() };
        var newDialog = new NavigationDialog(this.Session, page, new ResultRequest(step.Key.Value, step.Id), waiter, null);
        var result = await newDialog.OpenAsync(step, cancellationToken);
        return result is NavigationResult.Navigated ? await waiter.Task : new NavigationResult<TResult>.NotShown(result);
    }

    public ValueTask<NavigationResult> GoBackAsync(int steps = 1, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(steps, 1);
        return this.MoveAsync(this.index - (long)steps, NavigationMode.Back, cancellationToken);
    }

    public ValueTask<NavigationResult> GoForwardAsync(int steps = 1, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(steps, 1);
        return this.MoveAsync(this.index + (long)steps, NavigationMode.Forward, cancellationToken);
    }

    /// <summary>
    /// Goes back to the page that waits for the result of the nearest request at or before the entry.
    /// </summary>
    /// <param name="entry">The entry that is left.</param>
    /// <param name="completion">The result, or <c>null</c> to leave without one.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome.</returns>
    public ValueTask<NavigationResult> LeaveAsync(HistoryEntry entry, Completion? completion, CancellationToken cancellationToken)
    {
        this.EnsureCanNavigate();
        var position = this.history.IndexOf(entry);
        if (this.status != NavigatorStatus.Active || position < 0 || position > this.index)
        {
            return ValueTask.FromResult<NavigationResult>(new NavigationResult.Superseded());
        }

        for (var candidate = position; candidate > 0; candidate--)
        {
            var key = this.history[candidate].Entry.Key;
            if (this.history.Take(candidate).FirstOrDefault(x => x.Entry.ResultRequest?.EntryKey == key) is { } caller)
            {
                completion?.EnsureFits(this.Session.FindWaiter(key));
                return this.GoToAsync(NavigationStep.ToExisting(NavigationMode.Back, caller) with { Completion = completion }, cancellationToken);
            }
        }

        return this.dialog != null
            ? this.dialog.LeaveAsync(completion, cancellationToken)
            : this.MoveAsync(position - 1, NavigationMode.Back, cancellationToken);
    }

    public ValueTask<NavigationResult> GoToAsync(NavigationStep step, CancellationToken cancellationToken)
    {
        this.EnsureCanNavigate();
        return this.RunAsync(step.Mode, step.Id, step.Completion != null, () => this.Show(step), cancellationToken);
    }

    /// <summary>
    /// Asks the pages that would be left and makes the change if they agree. A newer request takes over until the change is made.
    /// </summary>
    /// <param name="mode">The mode.</param>
    /// <param name="to">The id that would be shown.</param>
    /// <param name="isCompleting">Whether a result is given.</param>
    /// <param name="change">Makes the change.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome.</returns>
    public async ValueTask<NavigationResult> RunAsync(NavigationMode mode, Id? to, bool isCompleting, Func<NavigationResult> change, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (this.status != NavigatorStatus.Active)
        {
            return new NavigationResult.Superseded();
        }

        using var request = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var previous = this.pending;
        this.pending = request;
        try
        {
            previous?.Cancel();
            if (this.pending == request && this.CurrentPage is { } page)
            {
                NavigationEntry? refusedBy;
                try
                {
                    refusedBy = await page.FindRefusalAsync(new NavigationRequest(mode, page.Entry, to, isCompleting, this), request.Token);
                }
                catch (OperationCanceledException) when (this.pending != request)
                {
                    return new NavigationResult.Superseded();
                }

                if (this.pending == request)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (refusedBy != null)
                    {
                        return new NavigationResult.Refused(refusedBy);
                    }
                }
            }

            if (this.pending != request)
            {
                return new NavigationResult.Superseded();
            }

            // Dialogs close even if a callback of the app threw.
            var errors = new CallbackErrors();
            NavigationResult? changed = null;
            errors.Run(() => changed = change());
            if (this.pending == request)
            {
                this.pending = null;
            }

            await this.Session.RunPresenterActionsAsync(errors);
            errors.Throw();
            return changed!;
        }
        finally
        {
            if (this.pending == request)
            {
                this.pending = null;
            }
        }
    }

    /// <summary>
    /// Finds what the back request of the platform goes to, the innermost first.
    /// </summary>
    /// <returns>The navigator that goes back or the dialog that closes, or neither.</returns>
    public (Navigator? Navigator, NavigationDialog? Dialog) FindBackTarget()
    {
        if (!this.HandlesBack || this.status != NavigatorStatus.Active)
        {
            return default;
        }

        if (this.CurrentPage is { } page)
        {
            if (page.Dialogs is [.., var topmost])
            {
                var target = topmost.NavigatorCore.FindBackTarget();
                return target == default ? (null, topmost) : target;
            }

            foreach (var nested in page.NestedNavigators.Reverse())
            {
                var target = nested.FindBackTarget();
                if (target != default)
                {
                    return target;
                }
            }
        }

        return this.CanGoBack ? (this, null) : default;
    }

    public NavigatorSnapshot Capture(bool includeDialogs)
    {
        return this.saved ?? new NavigatorSnapshot(this.Name, this.index, this.history.Select((x, i) => x.Capture(i == this.index, includeDialogs)).ToList());
    }

    public void Activate(NavigationMode mode, CallbackErrors errors)
    {
        this.status = NavigatorStatus.Active;
        if (this.saved is { } snapshot)
        {
            this.saved = null;
            errors.Run(() => this.Restore(snapshot, mode, errors));
        }
        else
        {
            this.CurrentPage?.Activate(mode, null, false, null, errors);
        }
    }

    public void Deactivate(NavigationMode mode, CallbackErrors errors)
    {
        if (this.status == NavigatorStatus.Active)
        {
            this.status = NavigatorStatus.Inactive;
            this.CancelPending(errors);
            this.CurrentPage?.Deactivate(mode, null, errors);
        }
    }

    public void Discard()
    {
        this.status = NavigatorStatus.Inactive;
        this.saved = null;
        var errors = new CallbackErrors();
        this.Clear(errors);
        errors.Throw();
    }

    public void Restore(NavigatorSnapshot snapshot, NavigationMode mode, CallbackErrors errors)
    {
        if (snapshot.Index < -1 || snapshot.Index >= snapshot.Entries.Count)
        {
            throw new FormatException($"The saved history of {this.Name} has no entry {snapshot.Index}.");
        }

        for (var position = 0; position < snapshot.Entries.Count; position++)
        {
            // An update of the app may have removed the route.
            var id = snapshot.Entries[position].ParseId();
            if (this.Session.Routes.Find(id) is { } route)
            {
                this.history.Add(new HistoryEntry(this.Session, route, snapshot.Entries[position], id));
            }

            if (position == snapshot.Index)
            {
                this.index = this.history.Count - 1;
            }
        }

        this.index = this.index < 0 && this.history.Count > 0 ? 0 : this.index;
        if (this.CurrentEntry is not { } current)
        {
            return;
        }

        Exception? stateError;
        this.isChanging = true;
        try
        {
            this.SettleResults(null, errors);
            current.Page = NavigationPage.Create(this.Session, this, current, out stateError);
        }
        catch
        {
            this.Clear(errors);
            throw;
        }
        finally
        {
            this.isChanging = false;
            this.UpdateStacks();
        }

        current.Page.Activate(mode, null, true, stateError, errors);
        if (this.CurrentEntry == current && this.status == NavigatorStatus.Active)
        {
            this.RestoreDialogs(current, errors);
            this.NotifyNavigated(mode, null, current, errors);
        }
    }

    public void Reset(CallbackErrors errors)
    {
        this.Clear(errors);
        errors.Run(this.NotifyChanged);
    }

    private void RestoreDialogs(HistoryEntry current, CallbackErrors errors)
    {
        var snapshots = current.Dialogs;
        current.Dialogs = [];
        if (this.Session.DialogPresenter == null)
        {
            return;
        }

        foreach (var snapshot in snapshots)
        {
            var restored = NavigationDialog.Restore(this.Session, current.Page!, snapshot);
            current.Page!.AddDialog(restored);
            restored.NavigatorCore.Activate(NavigationMode.Restored, errors);
            if (restored.NavigatorCore.Current == null)
            {
                errors.Run(restored.Discard);
            }
            else
            {
                this.Session.AddPresenterAction(restored.ShowAsync);
            }
        }
    }

    private async ValueTask<NavigationResult> FollowAsync(IReadOnlyList<NavigationStep> steps, NavigationOptions options, CancellationToken cancellationToken)
    {
        var navigator = this;
        for (var position = 0; ; position++)
        {
            var step = steps[position];
            var isLast = position == steps.Count - 1;
            if (isLast || navigator.CurrentEntry?.Shows(step.Id) != true)
            {
                var result = await navigator.GoToAsync(NavigationStep.ToNew(step.Id, step.Route!, options), cancellationToken);
                if (isLast || result is not NavigationResult.Navigated)
                {
                    return result;
                }

                options = default;
            }

            navigator = navigator.CurrentPage?.RouteNavigator ?? navigator;
        }
    }

    private ValueTask<NavigationResult> MoveAsync(long position, NavigationMode mode, CancellationToken cancellationToken)
    {
        this.EnsureCanNavigate();
        return position < 0 || position >= this.history.Count || this.index < 0
            ? ValueTask.FromResult<NavigationResult>(new NavigationResult.NothingToGoTo())
            : this.GoToAsync(NavigationStep.ToExisting(mode, this.history[(int)position]), cancellationToken);
    }

    private NavigationResult Show(NavigationStep step)
    {
        var errors = new CallbackErrors();
        var leaving = this.CurrentEntry;
        var from = leaving?.Entry;
        HistoryEntry target;
        Exception? stateError = null;
        var wasRecreated = false;
        ResultWaiter? completed = null;
        ResultRequest? completedRequest = null;
        this.isChanging = true;
        try
        {
            // Everything that can fail in the app comes first, so a failure leaves the navigator as it was.
            var state = leaving?.Page!.Capture(false);
            target = step.Existing ?? new HistoryEntry(this.Session, step.Route!, new NavigationEntry(step.Key ?? this.Session.NextKey(), step.Id));
            if (target.Page == null)
            {
                try
                {
                    target.Page = NavigationPage.Create(this.Session, this, target, out stateError);
                }
                catch (InvalidParametersException exception)
                {
                    return new NavigationResult.InvalidParameters(target.Entry.Id, exception.InnerException!);
                }

                wasRecreated = step.Existing != null;
            }

            if (leaving != null)
            {
                leaving.Apply(state!);
                if (step.Waiter != null)
                {
                    leaving.Entry = leaving.Entry with { ResultRequest = new ResultRequest(target.Entry.Key, target.Entry.Id) };
                    this.Session.AddWaiter(target.Entry.Key, step.Waiter);
                }

                from = leaving.Entry;
            }

            var removed = this.ChangeHistory(step.Behavior, target);
            this.Cache.Remove(target);
            if (step.Completion != null && target.Entry.ResultRequest is { } request)
            {
                completedRequest = request;
                completed = this.Session.RemoveWaiter(request.EntryKey);
            }

            this.SettleResults(removed, errors);
            this.UpdateStacks();
            leaving?.Page!.Deactivate(step.Mode, target.Entry, errors);
            foreach (var entry in removed)
            {
                this.Remove(entry, errors);
            }

            if (leaving != null && this.history.Contains(leaving))
            {
                this.Cache.Add(leaving);
            }

            errors.Run(this.Cache.Trim);
        }
        finally
        {
            this.isChanging = false;
        }

        // The page may be gone after this, if its view model navigates on at once.
        var page = target.Page;
        page.Activate(step.Mode, from, wasRecreated, stateError, errors);
        if (completedRequest != null)
        {
            errors.Run(() => step.Completion!.Deliver(completed, completedRequest, page.ViewModel));
        }

        // If the view model navigated on at once, that navigation has told already.
        if (this.CurrentEntry == target)
        {
            this.NotifyNavigated(step.Mode, from, target, errors);
        }

        errors.Throw();
        return new NavigationResult.Navigated(target.Entry);
    }

    private List<HistoryEntry> ChangeHistory(NavigationHistoryBehavior? behavior, HistoryEntry target)
    {
        var removed = new List<HistoryEntry>();
        switch (behavior)
        {
            case null:
                this.index = this.history.IndexOf(target);
                break;
            case NavigationHistoryBehavior.ReplaceCurrent when this.index >= 0:
                removed.Add(this.history[this.index]);
                this.history[this.index] = target;
                break;
            case NavigationHistoryBehavior.Clear:
                removed.AddRange(this.history);
                this.history.Clear();
                this.history.Add(target);
                this.index = 0;
                break;
            default:
                this.RemoveFrom(this.index + 1, removed);
                this.history.Add(target);
                this.index++;
                break;
        }

        return removed;
    }

    /// <summary>
    /// A request for a result ends when the page that gives it is left backwards or removed. Such a page is not kept in the forward stack, since nobody would get its result.
    /// </summary>
    /// <param name="removed">Receives the entries that were removed.</param>
    /// <param name="errors">The errors.</param>
    private void SettleResults(List<HistoryEntry>? removed, CallbackErrors errors)
    {
        for (var position = 0; position < this.history.Count; position++)
        {
            var entry = this.history[position];
            if (entry.Entry.ResultRequest is not { } request)
            {
                continue;
            }

            var target = this.history.FindIndex(x => x.Entry.Key == request.EntryKey);
            if (target > position && target <= this.index)
            {
                continue;
            }

            entry.Entry = entry.Entry with { ResultRequest = null };
            this.Session.RemoveWaiter(request.EntryKey)?.Cancel();
            if (target > this.index)
            {
                var ended = removed ?? [];
                this.RemoveFrom(target, ended);
                if (removed == null)
                {
                    ended.ForEach(x => this.Remove(x, errors));
                }
            }
        }
    }

    private void RemoveFrom(int position, List<HistoryEntry> removed)
    {
        removed.AddRange(this.history.Skip(position));
        this.history.RemoveRange(position, this.history.Count - position);
    }

    private void Remove(HistoryEntry entry, CallbackErrors errors)
    {
        this.Cache.Remove(entry);
        if (entry.Entry.ResultRequest is { } request)
        {
            this.Session.RemoveWaiter(request.EntryKey)?.Cancel();
        }

        if (entry.Page is { } page)
        {
            entry.Page = null;
            errors.Run(page.Discard);
        }
    }

    private void Clear(CallbackErrors errors)
    {
        this.CancelPending(errors);
        var removed = this.history.ToArray();
        this.history.Clear();
        this.index = -1;
        foreach (var entry in removed)
        {
            this.Remove(entry, errors);
        }

        this.UpdateStacks();
    }

    private void CancelPending(CallbackErrors errors)
    {
        if (this.pending is { } request)
        {
            this.pending = null;
            errors.Run(request.Cancel);
        }
    }

    private void UpdateStacks()
    {
        this.BackStack = this.history.Take(Math.Max(this.index, 0)).Select(x => x.Entry).ToArray();
        this.ForwardStack = this.history.Skip(this.index + 1).Select(x => x.Entry).ToArray();
    }

    private NavigationStep CreateStep<TViewModel, TParameters>(TParameters parameters, NavigationOptions options)
        where TParameters : IValueIdentifiable<TParameters>
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var route = this.Session.Routes.Get(typeof(TViewModel), typeof(TParameters));
        return NavigationStep.ToNew(route.CreateId(parameters.GetId(ValueIdOptions.InvariantWithoutTypeMetadata)), route, options);
    }

    private NavigationPage EnsureHasPage()
    {
        return this.CurrentPage ?? throw new InvalidOperationException($"The navigator {this.Name} shows no page that could get the result.");
    }

    private void EnsureCanNavigate()
    {
        if (this.status == NavigatorStatus.NotStarted)
        {
            throw new InvalidOperationException(
                $"The navigator {this.Name} cannot navigate before its page is shown, because its saved pages are not restored yet. Navigate in {nameof(INavigationAware)}.{nameof(INavigationAware.OnNavigatedTo)} if {nameof(INavigator.Current)} is null.");
        }

        if (this.isChanging)
        {
            throw new InvalidOperationException(
                $"The navigator {this.Name} is about to show another page. Navigate in {nameof(INavigationAware)}.{nameof(INavigationAware.OnNavigatedTo)}, not in a constructor, while state is captured or restored, or in {nameof(INavigationAware.OnNavigatedFrom)}.");
        }
    }

    private void NotifyNavigated(NavigationMode mode, NavigationEntry? from, HistoryEntry to, CallbackErrors errors)
    {
        errors.Run(this.NotifyChanged);
        errors.Run(() => this.Navigated?.Invoke(this, new NavigatedEventArgs(mode, from, to.Entry)));
    }

    private void NotifyChanged()
    {
        this.OnPropertyChanged(nameof(this.Current));
        this.OnPropertyChanged(nameof(this.CurrentPage));
        this.OnPropertyChanged(nameof(this.BackStack));
        this.OnPropertyChanged(nameof(this.ForwardStack));
        this.OnPropertyChanged(nameof(this.CanGoBack));
        this.OnPropertyChanged(nameof(this.CanGoForward));
        this.Session.NotifyChanged();
    }

    private void OnPropertyChanged(string propertyName)
    {
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
