// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BrowserStorage.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor;

/// <summary>
/// The storages of a browser.
/// </summary>
public enum BrowserStorage
{
    /// <summary>Each tab has its own, which is there as long as the tab, also when it is reloaded or opened again after it was closed.</summary>
    Session,

    /// <summary>All tabs share it, and it stays when the browser is closed. The tab that saves last wins.</summary>
    Local,
}
