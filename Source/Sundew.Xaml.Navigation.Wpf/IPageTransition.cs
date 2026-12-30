// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IPageTransition.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System.Threading;
using System.Threading.Tasks;
using System.Windows;

/// <summary>
/// Shows how one page gives way to the next.
/// </summary>
public interface IPageTransition
{
    /// <summary>
    /// Plays the transition. Both elements lie on top of each other, and the page that is left is taken away when the task completes.
    /// </summary>
    /// <param name="from">Holds the page that is left.</param>
    /// <param name="to">Holds the page that is coming. Whatever is changed on it must be back to normal when the task completes, also when it is cancelled.</param>
    /// <param name="isForward"><c>false</c> to play it in reverse, for going back.</param>
    /// <param name="cancellationToken">Cancelled when the next page is already on its way or the host goes away.</param>
    /// <returns>A task that completes when the transition is over.</returns>
    Task StartAsync(FrameworkElement from, FrameworkElement to, bool isForward, CancellationToken cancellationToken);
}
