// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationOptions.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

/// <summary>
/// Options for navigating to a new page.
/// </summary>
/// <param name="History">What the new page does to the history.</param>
public readonly record struct NavigationOptions(NavigationHistoryBehavior History = NavigationHistoryBehavior.Push)
{
    /// <summary>
    /// Gets options that put the new page in the place of the current one.
    /// </summary>
    public static NavigationOptions ReplaceCurrent => new(NavigationHistoryBehavior.ReplaceCurrent);

    /// <summary>
    /// Gets options that make the new page the only one in the history.
    /// </summary>
    public static NavigationOptions ClearHistory => new(NavigationHistoryBehavior.Clear);
}
