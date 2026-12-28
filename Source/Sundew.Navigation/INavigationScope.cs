// --------------------------------------------------------------------------------------------------------------------
// <copyright file="INavigationScope.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Identification;

/// <summary>
/// What a view model can do with its own entry. It is handed to the view model when that is created.
/// </summary>
public interface INavigationScope
{
    /// <summary>
    /// Gets the entry of the view model.
    /// </summary>
    NavigationEntry Entry { get; }

    /// <summary>
    /// Gets the navigator that shows the view model.
    /// </summary>
    INavigator Navigator { get; }

    /// <summary>
    /// Creates a navigator that is saved, restored and discarded together with the entry of the view model.
    /// One created in the constructor gets its saved pages back before <see cref="INavigationAware.OnNavigatedTo"/> is called,
    /// so that is the place to navigate to a first page if <see cref="INavigator.Current"/> is <c>null</c>.
    /// </summary>
    /// <param name="name">The name, which is unique in the view model.</param>
    /// <param name="cacheCapacity">The capacity of the page cache, or <c>null</c> for the capacity the session was built with.</param>
    /// <returns>The navigator.</returns>
    INavigator CreateNavigator(string name, int? cacheCapacity = null);

    /// <summary>
    /// Gives a result, which leaves the page for the one that waits for it, or closes the dialog.
    /// The nearest request at or before this page in the history gets the result, so the last page of several can give it.
    /// If no page waits for a result, this goes back.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="result">The result.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome of leaving the page.</returns>
    ValueTask<NavigationResult> CompleteAsync<TResult>(TResult result, CancellationToken cancellationToken = default)
        where TResult : IValueIdentifiable<TResult>;

    /// <summary>
    /// Leaves the page as <see cref="CompleteAsync"/> does, but without a result.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome of leaving the page.</returns>
    ValueTask<NavigationResult> CancelAsync(CancellationToken cancellationToken = default);
}
