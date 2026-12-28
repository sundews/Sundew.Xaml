// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StateExtensions.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;
using System.Runtime.CompilerServices;
using Sundew.Base.Identification;

/// <summary>
/// Extends the state builder and the state with nested state contributors.
/// </summary>
public static class StateExtensions
{
    /// <summary>
    /// Adds the state of a nested contributor as a named branch.
    /// </summary>
    /// <param name="state">The state of the parent.</param>
    /// <param name="contributor">The nested contributor, <c>null</c> adds nothing.</param>
    /// <param name="name">The name of the branch, filled in by the compiler.</param>
    /// <returns>The builder.</returns>
    public static ValueIdBuilder AddState(this ValueIdBuilder state, IStateContributor? contributor, [CallerArgumentExpression(nameof(contributor))] string? name = null)
    {
        if (contributor == null)
        {
            return state;
        }

        var contributorState = new ValueIdBuilder(contributor.GetType(), state.Options);
        contributor.CaptureState(contributorState);
        return state.Add(contributorState.Build(), name);
    }

    /// <summary>
    /// Restores a nested contributor from its branch. Does nothing if there is no such branch.
    /// </summary>
    /// <param name="state">The state of the parent.</param>
    /// <param name="contributor">The nested contributor.</param>
    /// <param name="formatProvider">The format provider.</param>
    /// <param name="name">The name of the branch, filled in by the compiler.</param>
    public static void RestoreChild(this ValueId state, IStateContributor? contributor, IFormatProvider formatProvider, [CallerArgumentExpression(nameof(contributor))] string? name = null)
    {
        if (contributor != null && name != null && state.TryGetValueId(name, out var contributorState) && contributorState.Value is ComplexValue)
        {
            contributor.RestoreState(contributorState, formatProvider);
        }
    }
}
