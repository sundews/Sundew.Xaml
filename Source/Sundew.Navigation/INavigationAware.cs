// --------------------------------------------------------------------------------------------------------------------
// <copyright file="INavigationAware.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Implemented by a view model that wants to know when its page is navigated to and from, or wants to have a say in being left.
/// The calls are the same whether pages are cached or not.
/// </summary>
public interface INavigationAware
{
    /// <summary>
    /// Asks whether the page can be left. May wait for the user to answer.
    /// </summary>
    /// <param name="request">The request that would leave the page.</param>
    /// <param name="cancellationToken">Cancelled when a newer request has taken over, in which case the answer is not used.</param>
    /// <returns><c>true</c>, if the page can be left, otherwise <c>false</c>.</returns>
    ValueTask<bool> CanLeaveAsync(NavigationRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Called when the page is shown. This is the place to navigate on, for example to give a nested navigator its first page.
    /// </summary>
    /// <param name="context">The context.</param>
    void OnNavigatedTo(NavigationContext context);

    /// <summary>
    /// Called when the page is left. Navigating is not possible here.
    /// </summary>
    /// <param name="context">The context.</param>
    void OnNavigatedFrom(NavigationContext context);
}
