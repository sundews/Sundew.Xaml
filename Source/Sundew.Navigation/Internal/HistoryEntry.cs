// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HistoryEntry.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System.Collections.Generic;
using System.Linq;
using Sundew.Base.Identification;

/// <summary>
/// An entry with what only the navigator needs: its page while there is one, and what was saved for its nested navigators.
/// </summary>
internal sealed class HistoryEntry
{
    private readonly NavigationSession session;

    public HistoryEntry(NavigationSession session, Route route, NavigationEntry entry)
    {
        this.session = session;
        this.Route = route;
        this.Entry = entry;
    }

    public HistoryEntry(NavigationSession session, Route route, EntrySnapshot snapshot, Id id)
        : this(session, route, new NavigationEntry(new InstanceId(snapshot.Key), id, snapshot.ResultRequest?.ToRequest()))
    {
        this.Navigators = snapshot.Navigators ?? [];
        this.Dialogs = snapshot.Dialogs ?? [];
    }

    public Route Route { get; }

    public NavigationEntry Entry { get; set; }

    public NavigationPage? Page { get; set; }

    public IReadOnlyList<NavigatorSnapshot> Navigators { get; private set; } = [];

    /// <summary>Gets or sets the dialogs to open again, which only a restored session has.</summary>
    public IReadOnlyList<DialogSnapshot> Dialogs { get; set; } = [];

    /// <summary>
    /// Gets a value indicating whether code in the page still awaits a result. The page has to stay then: the result would reach a view model that is not shown otherwise.
    /// </summary>
    public bool IsAwaitingResult =>
        (this.Entry.ResultRequest is { } request && this.session.FindWaiter(request.EntryKey) != null) || this.Page?.IsAwaitingResult == true;

    public void Apply(PageState state)
    {
        this.Entry = this.Entry with { Id = this.Entry.Id with { Fragment = state.Fragment } };
        this.Navigators = state.Navigators;
    }

    public bool Shows(Id id)
    {
        return (this.Entry.Id with { Fragment = null }).ToString() == (id with { Fragment = null }).ToString();
    }

    public EntrySnapshot Capture(bool isCurrent, bool includeDialogs)
    {
        var state = isCurrent && this.Page != null
            ? this.Page.Capture(includeDialogs)
            : new PageState(this.Entry.Id.Fragment, this.Navigators, []);
        return new EntrySnapshot(
            this.Entry.Key.Number,
            (this.Entry.Id with { Fragment = state.Fragment }).ToString(),
            this.Entry.ResultRequest is { } request ? ResultRequestSnapshot.From(request) : null,
            state.Navigators.Any() ? state.Navigators : null,
            state.Dialogs.Any() ? state.Dialogs : null);
    }
}
