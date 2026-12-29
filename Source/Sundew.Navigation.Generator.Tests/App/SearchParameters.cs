// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SearchParameters.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

using System;
using System.Collections.Generic;
using Sundew.Base.Collections.Immutable;

[RouteParameters]
public sealed partial record SearchParameters(
    string Text,
    DayOfWeek Day,
    int? Limit,
    Money MaxPrice,
    Address? Near,
    ValueList<string> Tags,
    IReadOnlyDictionary<string, int> Weights,
    int Id = 5)
{
    public DayOfWeek? Until { get; init; } = DayOfWeek.Sunday;

    public required string Language { get; init; }

    public bool Equals(SearchParameters? other) => other?.ToString() == this.ToString();

    public override int GetHashCode() => this.Id;
}
