// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigatorStatus.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

internal enum NavigatorStatus
{
    /// <summary>The page that owns the navigator is being created, and saved pages are not restored yet.</summary>
    NotStarted,

    /// <summary>The page that owns the navigator is shown.</summary>
    Active,

    /// <summary>The page that owns the navigator is not shown.</summary>
    Inactive,
}
