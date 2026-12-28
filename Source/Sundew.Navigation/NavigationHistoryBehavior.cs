// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationHistoryBehavior.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

/// <summary>
/// What a new page does to the history.
/// </summary>
public enum NavigationHistoryBehavior
{
    /// <summary>The page is added after the current one and the forward stack is cleared.</summary>
    Push,

    /// <summary>The page takes the place of the current one, and both stacks stay.</summary>
    ReplaceCurrent,

    /// <summary>The page becomes the only one.</summary>
    Clear,
}
