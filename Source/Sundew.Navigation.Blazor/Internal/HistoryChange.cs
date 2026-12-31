// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HistoryChange.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Internal;

/// <summary>
/// What the browser has to do.
/// </summary>
/// <param name="Position">The entry to go to first.</param>
/// <param name="Write">What to do with the address there.</param>
/// <param name="Uri">The address.</param>
/// <param name="Scrolling">Where to scroll to.</param>
internal sealed record HistoryChange(int Position, HistoryWrite Write, string Uri, Scrolling Scrolling);
