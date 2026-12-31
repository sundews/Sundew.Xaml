// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationPage.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Identification;
using Sundew.Navigation.Internal;

/// <summary>
/// A view model that was created for an entry, together with the view a host made for it.
/// </summary>
public sealed class NavigationPage
{
    private readonly NavigationSession session;
    private readonly Navigator navigator;
    private readonly HistoryEntry entry;
    private readonly List<Navigator> navigators = new();
    private readonly List<NavigationDialog> dialogs = new();
    private NavigationMode mode;
    private bool isActive;
    private bool isDiscarded;

    private NavigationPage(NavigationSession session, Navigator navigator, HistoryEntry entry)
    {
        this.session = session;
        this.navigator = navigator;
        this.entry = entry;
        this.ViewModel = entry.Route.Create(entry.Entry.Id, new NavigationScope(this, navigator, entry), session.Services);
    }

    /// <summary>
    /// Occurs when <see cref="Host"/> has changed.
    /// </summary>
    public event EventHandler? HostChanged;

    /// <summary>
    /// Gets the entry.
    /// </summary>
    public NavigationEntry Entry => this.entry.Entry;

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public object ViewModel { get; }

    /// <summary>
    /// Gets or sets the view, which is kept in the page cache together with the view model. Set by the host.
    /// </summary>
    public object? View { get; set; }

    /// <summary>
    /// Gets or sets the control that has the page on the screen, or <c>null</c> while none has. Set by the host.
    /// A restored page can have dialogs before it is on the screen, so a presenter waits for this.
    /// </summary>
    public object? Host
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                this.HostChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// Gets the dialogs that are open above the page, the topmost last.
    /// </summary>
    public IReadOnlyList<NavigationDialog> Dialogs => this.dialogs.ToArray();

    /// <summary>
    /// Gets the nested navigators the view model has created. The ones that are shown have <see cref="INavigator.HandlesBack"/> set.
    /// </summary>
    public IReadOnlyList<INavigator> Navigators => this.navigators.ToArray();

    internal IReadOnlyList<Navigator> NestedNavigators => this.navigators;

    /// <summary>
    /// Gets the navigator a route goes on in: the first one that is shown, so a link does not end in a tab nobody sees.
    /// </summary>
    internal Navigator? RouteNavigator => this.navigators.FirstOrDefault(x => x.HandlesBack) ?? this.navigators.FirstOrDefault();

    internal bool IsAwaitingResult => this.navigators.Any(x => x.IsAwaitingResult);

    /// <summary>
    /// Creates the view that was added for the view model. The host sets its data context and keeps it in <see cref="View"/>.
    /// </summary>
    /// <returns>The view, or <c>null</c> if none was added, so the host can use a data template instead.</returns>
    public object? CreateView()
    {
        return this.session.Views.TryGetValue(this.entry.Route.ViewModelType, out var factory) ? factory(this.session.Services) : null;
    }

    internal static NavigationPage Create(NavigationSession session, Navigator navigator, HistoryEntry entry, out Exception? stateError)
    {
        stateError = null;
        var page = new NavigationPage(session, navigator, entry);
        if (page.ViewModel is not IStateContributor contributor || entry.Entry.Id.Fragment is not { } fragment)
        {
            return page;
        }

        try
        {
            contributor.RestoreState(new ValueId(null, new ComplexValue(fragment.Items)), CultureInfo.InvariantCulture);
            return page;
        }
        catch (Exception exception) when (exception is FormatException or OverflowException)
        {
            stateError = exception;
            page.Discard();
        }
        catch
        {
            page.Discard();
            throw;
        }

        return new NavigationPage(session, navigator, entry);
    }

    internal Navigator CreateNavigator(string name, int? cacheCapacity)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        if (this.isDiscarded)
        {
            throw new InvalidOperationException($"The page {this.Entry.Id} was discarded, so the navigator {name} cannot be created.");
        }

        if (this.navigators.Any(x => x.Name == name))
        {
            throw new ArgumentException($"The page {this.Entry.Id} already has a navigator named {name}.", nameof(name));
        }

        var saved = this.entry.Navigators.FirstOrDefault(x => x.Name == name);
        var nested = new Navigator(this.session, name, cacheCapacity ?? this.session.CacheCapacity, null, saved);
        this.navigators.Add(nested);
        if (this.isActive)
        {
            var errors = new CallbackErrors();
            nested.Activate(this.mode, errors);
            errors.Throw();
        }

        return nested;
    }

    internal void AddDialog(NavigationDialog dialog)
    {
        this.dialogs.Add(dialog);
    }

    internal void RemoveDialog(NavigationDialog dialog)
    {
        this.dialogs.Remove(dialog);
    }

    internal async ValueTask<NavigationEntry?> FindRefusalAsync(NavigationRequest request, CancellationToken cancellationToken)
    {
        var nestedNavigators = this.dialogs.Select(x => x.NavigatorCore).Reverse().Concat(this.navigators).ToArray();
        foreach (var nestedNavigator in nestedNavigators)
        {
            if (nestedNavigator.CurrentPage is { } nestedPage
                && await nestedPage.FindRefusalAsync(request, cancellationToken) is { } refusedBy)
            {
                return refusedBy;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        return this.ViewModel is INavigationAware navigationAware && !await navigationAware.CanLeaveAsync(request, cancellationToken)
            ? this.Entry
            : null;
    }

    internal PageState Capture(bool includeDialogs)
    {
        var fragment = this.Entry.Id.Fragment;
        if (this.ViewModel is IStateContributor contributor)
        {
            var state = new ValueIdBuilder(this.ViewModel.GetType(), ValueIdOptions.InvariantWithoutTypeMetadata);
            contributor.CaptureState(state);
            fragment = state.Build().Value is ComplexValue { Items.Count: > 0 } complexValue ? new Arguments(complexValue.Items) : null;
        }

        // A navigator the view model has not created (yet) keeps what was saved for it.
        var captured = this.navigators.Select(x => x.Capture(includeDialogs)).ToList();
        captured.AddRange(this.entry.Navigators.Where(x => this.navigators.All(navigator => navigator.Name != x.Name)));
        return new PageState(fragment, captured, includeDialogs ? this.dialogs.Select(x => x.Capture()).ToList() : []);
    }

    internal void Activate(NavigationMode newMode, NavigationEntry? from, bool wasRecreated, Exception? stateError, CallbackErrors errors)
    {
        this.mode = newMode;
        this.isActive = true;
        foreach (var nested in this.navigators.ToArray())
        {
            nested.Activate(newMode, errors);
        }

        if (this.ViewModel is INavigationAware navigationAware)
        {
            errors.Run(() => navigationAware.OnNavigatedTo(new NavigationContext(newMode, from, this.Entry, wasRecreated, this.navigator, stateError)));
        }
    }

    internal void Deactivate(NavigationMode newMode, NavigationEntry? to, CallbackErrors errors)
    {
        this.isActive = false;
        foreach (var dialog in this.dialogs.ToArray())
        {
            dialog.Close(null, errors);
        }

        foreach (var nested in this.navigators.ToArray())
        {
            nested.Deactivate(newMode, errors);
        }

        if (this.ViewModel is INavigationAware navigationAware)
        {
            errors.Run(() => navigationAware.OnNavigatedFrom(new NavigationContext(newMode, this.Entry, to, false, this.navigator)));
        }
    }

    internal void Discard()
    {
        if (this.isDiscarded)
        {
            return;
        }

        this.isDiscarded = true;
        this.isActive = false;
        var errors = new CallbackErrors();
        foreach (var dialog in this.dialogs.ToArray())
        {
            errors.Run(dialog.Discard);
        }

        foreach (var nested in this.navigators)
        {
            errors.Run(nested.Discard);
        }

        this.View = null;
        errors.Run(() => this.entry.Route.Release(this.ViewModel));
        errors.Throw();
    }
}
