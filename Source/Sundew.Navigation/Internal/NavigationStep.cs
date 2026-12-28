// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationStep.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using Sundew.Base.Identification;

/// <summary>
/// What a navigation does: it either adds a new entry or goes to an existing one.
/// </summary>
internal sealed record NavigationStep
{
    private NavigationStep(NavigationMode mode, Id id)
    {
        this.Mode = mode;
        this.Id = id;
    }

    public NavigationMode Mode { get; }

    public Id Id { get; }

    /// <summary>Gets the route of a new entry.</summary>
    public Route? Route { get; private init; }

    /// <summary>Gets what a new entry does to the history, or <c>null</c> for an existing one.</summary>
    public NavigationHistoryBehavior? Behavior { get; private init; }

    /// <summary>Gets the existing entry to go to.</summary>
    public HistoryEntry? Existing { get; private init; }

    /// <summary>Gets the key of a new entry, if it has to be known in advance.</summary>
    public InstanceId? Key { get; init; }

    /// <summary>Gets what waits for the result of a new entry.</summary>
    public ResultWaiter? Waiter { get; init; }

    /// <summary>Gets the result that is given to the existing entry.</summary>
    public Completion? Completion { get; init; }

    public static NavigationStep ToNew(Id id, Route route, NavigationOptions options)
    {
        var mode = options.History == NavigationHistoryBehavior.Push ? NavigationMode.New : NavigationMode.Replace;
        return new NavigationStep(mode, id) { Route = route, Behavior = options.History };
    }

    public static NavigationStep ToExisting(NavigationMode mode, HistoryEntry existing)
    {
        return new NavigationStep(mode, existing.Entry.Id) { Existing = existing };
    }
}
