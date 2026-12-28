// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationScope.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Identification;

internal sealed class NavigationScope(NavigationPage page, Navigator navigator, HistoryEntry entry) : INavigationScope
{
    public NavigationEntry Entry => entry.Entry;

    public INavigator Navigator => navigator;

    public INavigator CreateNavigator(string name, int? cacheCapacity = null)
    {
        return page.CreateNavigator(name, cacheCapacity);
    }

    public ValueTask<NavigationResult> CompleteAsync<TResult>(TResult result, CancellationToken cancellationToken = default)
        where TResult : IValueIdentifiable<TResult>
    {
        return navigator.LeaveAsync(entry, new Completion<TResult>(result), cancellationToken);
    }

    public ValueTask<NavigationResult> CancelAsync(CancellationToken cancellationToken = default)
    {
        return navigator.LeaveAsync(entry, null, cancellationToken);
    }
}
