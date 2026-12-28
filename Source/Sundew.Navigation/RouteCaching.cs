// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RouteCaching.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

/// <summary>
/// Whether the page of a route is kept while it is in the history but not shown.
/// </summary>
public enum RouteCaching
{
    /// <summary>The capacity of the page cache decides.</summary>
    Default,

    /// <summary>The page is kept as long as it is in the history, and does not count against the capacity.</summary>
    KeepAlive,

    /// <summary>The page is never kept.</summary>
    Never,
}
