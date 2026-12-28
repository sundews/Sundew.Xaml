// --------------------------------------------------------------------------------------------------------------------
// <copyright file="INavigationStore.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Stores a saved session.
/// </summary>
public interface INavigationStore
{
    /// <summary>
    /// Loads the session.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The session, or <c>null</c> if none was saved.</returns>
    ValueTask<string?> LoadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Saves the session. A host may block on this while the app is closing, so an implementation must not depend on the thread it was called from
    /// to finish: use <c>ConfigureAwait(false)</c>.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the session is saved.</returns>
    ValueTask SaveAsync(string session, CancellationToken cancellationToken);
}
