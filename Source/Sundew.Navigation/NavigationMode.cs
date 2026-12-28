// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationMode.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

/// <summary>
/// How a page is navigated to or from.
/// </summary>
public enum NavigationMode
{
    /// <summary>A new page is added to the history.</summary>
    New,

    /// <summary>A new page takes the place of the current one or of the whole history.</summary>
    Replace,

    /// <summary>The history is moved back.</summary>
    Back,

    /// <summary>The history is moved forward.</summary>
    Forward,

    /// <summary>The page is restored from a saved session.</summary>
    Restored,

    /// <summary>The dialog that shows the page is closed.</summary>
    Close,
}
