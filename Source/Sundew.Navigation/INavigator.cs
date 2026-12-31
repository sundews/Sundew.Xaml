// --------------------------------------------------------------------------------------------------------------------
// <copyright file="INavigator.cs" company="Sundews">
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

/// <summary>
/// Navigates between view models and keeps the history.
/// Use a navigator from one thread only, which is the UI thread in an app with a UI.
/// </summary>
/// <remarks>
/// <see cref="BackStack"/>, <see cref="Current"/> and <see cref="ForwardStack"/> read in that order are the history from the oldest to the newest entry:
/// going back shows the last entry of the back stack, and going forward shows the first entry of the forward stack.
/// An exception thrown by a constructor leaves the navigator as it was. An exception thrown by <see cref="INavigationAware.OnNavigatedTo"/> or
/// <see cref="INavigationAware.OnNavigatedFrom"/> reaches the caller after the navigation was carried out.
/// </remarks>
public interface INavigator : INotifyPropertyChanged
{
    /// <summary>
    /// Occurs when another entry is shown.
    /// </summary>
    event EventHandler<NavigatedEventArgs>? Navigated;

    /// <summary>
    /// Gets the session the navigator belongs to, which a host uses for back requests and to save.
    /// </summary>
    NavigationSession Session { get; }

    /// <summary>
    /// Gets the entry that is shown.
    /// </summary>
    NavigationEntry? Current { get; }

    /// <summary>
    /// Gets the page that is shown, which a host binds to.
    /// </summary>
    NavigationPage? CurrentPage { get; }

    /// <summary>
    /// Gets the entries that can be gone back to, oldest first.
    /// </summary>
    IReadOnlyList<NavigationEntry> BackStack { get; }

    /// <summary>
    /// Gets the entries that can be gone forward to, nearest first.
    /// </summary>
    IReadOnlyList<NavigationEntry> ForwardStack { get; }

    /// <summary>
    /// Gets a value indicating whether <see cref="GoBackAsync"/> has an entry to go to.
    /// </summary>
    bool CanGoBack { get; }

    /// <summary>
    /// Gets a value indicating whether <see cref="GoForwardAsync"/> has an entry to go to.
    /// </summary>
    bool CanGoForward { get; }

    /// <summary>
    /// Gets or sets a value indicating whether the back request of the platform reaches this navigator, see <see cref="NavigationSession.GoBackAsync"/>.
    /// A page with a navigator per tab sets it to <c>false</c> for the tabs that are not shown. The default is <c>true</c>.
    /// </summary>
    bool HandlesBack { get; set; }

    /// <summary>
    /// Gets the page cache.
    /// </summary>
    PageCache Cache { get; }

    /// <summary>
    /// Navigates to a view model without parameters.
    /// </summary>
    /// <typeparam name="TViewModel">The type of the view model.</typeparam>
    /// <param name="options">The options.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome.</returns>
    ValueTask<NavigationResult> NavigateAsync<TViewModel>(NavigationOptions options = default, CancellationToken cancellationToken = default)
        where TViewModel : IRoutable;

    /// <summary>
    /// Navigates to a view model with parameters.
    /// </summary>
    /// <typeparam name="TViewModel">The type of the view model.</typeparam>
    /// <typeparam name="TParameters">The type of the parameters.</typeparam>
    /// <param name="parameters">The parameters. The view model gets a copy read from the entry, the same as when it is created again later.</param>
    /// <param name="options">The options.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome.</returns>
    ValueTask<NavigationResult> NavigateAsync<TViewModel, TParameters>(TParameters parameters, NavigationOptions options = default, CancellationToken cancellationToken = default)
        where TViewModel : IRoutable<TParameters>
        where TParameters : IValueIdentifiable<TParameters>;

    /// <summary>
    /// Navigates along a route, such as a deep link. Each id is shown by the first nested navigator of the page before it that has <see cref="HandlesBack"/> set, or by the same navigator if that page has none.
    /// A page on the way that is already shown is kept. Nothing is navigated if one of the routes is unknown.
    /// </summary>
    /// <param name="route">The route.</param>
    /// <param name="options">The options, used for the first page that is not shown already.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome of the last navigation.</returns>
    ValueTask<NavigationResult> NavigateAsync(IdRoute route, NavigationOptions options = default, CancellationToken cancellationToken = default);

    /// <summary>
    /// Navigates to a view model and waits for its result. The current page is kept until then, whatever the capacity of the page cache is.
    /// If the app is closed meanwhile, nothing waits any more, and the restored view model gets the result through <see cref="IResultReceiver{TResult}"/>.
    /// </summary>
    /// <typeparam name="TViewModel">The type of the view model.</typeparam>
    /// <typeparam name="TParameters">The type of the parameters.</typeparam>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="parameters">The parameters.</param>
    /// <param name="cancellationToken">The cancellation token, which only covers showing the page.</param>
    /// <returns>The result.</returns>
    ValueTask<NavigationResult<TResult>> NavigateForResultAsync<TViewModel, TParameters, TResult>(TParameters parameters, CancellationToken cancellationToken = default)
        where TViewModel : IRoutable<TParameters, TResult>
        where TParameters : IValueIdentifiable<TParameters>
        where TResult : IValueIdentifiable<TResult>;

    /// <summary>
    /// Shows a view model in a dialog above the current page and waits for its result. The dialog is closed if the current page is left.
    /// </summary>
    /// <typeparam name="TViewModel">The type of the view model.</typeparam>
    /// <typeparam name="TParameters">The type of the parameters.</typeparam>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="parameters">The parameters.</param>
    /// <param name="cancellationToken">The cancellation token, which only covers showing the dialog.</param>
    /// <returns>The result.</returns>
    ValueTask<NavigationResult<TResult>> ShowDialogAsync<TViewModel, TParameters, TResult>(TParameters parameters, CancellationToken cancellationToken = default)
        where TViewModel : IRoutable<TParameters, TResult>
        where TParameters : IValueIdentifiable<TParameters>
        where TResult : IValueIdentifiable<TResult>;

    /// <summary>
    /// Goes back in the history.
    /// </summary>
    /// <param name="steps">The number of entries to go back.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome.</returns>
    ValueTask<NavigationResult> GoBackAsync(int steps = 1, CancellationToken cancellationToken = default);

    /// <summary>
    /// Goes forward in the history.
    /// </summary>
    /// <param name="steps">The number of entries to go forward.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The outcome.</returns>
    ValueTask<NavigationResult> GoForwardAsync(int steps = 1, CancellationToken cancellationToken = default);
}
