// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SearchViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

[Route("search")]
public sealed class SearchViewModel(SearchParameters parameters) : IRoutable<SearchParameters>
{
    public SearchParameters Parameters { get; } = parameters;
}
