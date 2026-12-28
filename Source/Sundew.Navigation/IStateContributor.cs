// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IStateContributor.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;
using Sundew.Base.Identification;

/// <summary>
/// Implemented by a view model, or anything it owns, that has state to keep in the history.
/// The state is captured every time the page is left and when the session is saved, whether the page is cached or not.
/// When the page is left this happens before <see cref="INavigationAware.OnNavigatedFrom"/>, so what that changes is not part of the state.
/// </summary>
public interface IStateContributor
{
    /// <summary>
    /// Writes the state.
    /// </summary>
    /// <param name="state">The builder to add the state to.</param>
    void CaptureState(ValueIdBuilder state);

    /// <summary>
    /// Reads the state back. Only called on a new instance, never on one that came from the page cache.
    /// A <see cref="FormatException"/> or an <see cref="OverflowException"/> means that the state cannot be read, for example because a property changed its type
    /// since the state was saved: the page is then created again without its state, see <see cref="NavigationContext.StateError"/>.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <param name="formatProvider">The format provider the state was written with.</param>
    void RestoreState(ValueId state, IFormatProvider formatProvider);
}
