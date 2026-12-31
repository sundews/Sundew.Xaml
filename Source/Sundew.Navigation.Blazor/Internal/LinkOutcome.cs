// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LinkOutcome.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Internal;

/// <summary>
/// What became of a link.
/// </summary>
internal enum LinkOutcome
{
    /// <summary>It was navigated along, although a page may have refused.</summary>
    Followed,

    /// <summary>Its page is shown already.</summary>
    AlreadyShown,

    /// <summary>It leads to no page.</summary>
    Failed,

    /// <summary>The browser loads it from the server.</summary>
    LeftToServer,
}
