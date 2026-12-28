// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationRequest.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using Sundew.Base.Identification;

/// <summary>
/// A request to navigate, given to the pages that would be left.
/// </summary>
/// <param name="Mode">The mode.</param>
/// <param name="From">The entry that would be left in <paramref name="Navigator"/>. A page of a nested navigator sees the entry of the outer page here.</param>
/// <param name="To">The route that would be shown, or <c>null</c> if a dialog would be closed.</param>
/// <param name="IsCompleting">A value indicating whether the page is left because it gives its result, so there is nothing to lose.</param>
/// <param name="Navigator">The navigator that was asked to navigate.</param>
public sealed record NavigationRequest(NavigationMode Mode, NavigationEntry From, Id? To, bool IsCompleting, INavigator Navigator);
