// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationContext.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;

/// <summary>
/// Tells a view model how it was navigated to or from.
/// </summary>
/// <param name="Mode">The mode.</param>
/// <param name="From">The entry that is left, or <c>null</c> if there is none in this navigator, for example because an outer page is shown again.</param>
/// <param name="To">The entry that is shown, or <c>null</c> if there is none in this navigator.</param>
/// <param name="WasRecreated">A value indicating whether the view model is a new one for an entry that was visited before, so its state came from the entry and not from the page cache.</param>
/// <param name="Navigator">The navigator that shows the page.</param>
/// <param name="StateError">The error, if the state of the entry could not be read, and the view model starts without it.</param>
public sealed record NavigationContext(
    NavigationMode Mode,
    NavigationEntry? From,
    NavigationEntry? To,
    bool WasRecreated,
    INavigator Navigator,
    Exception? StateError = null);
