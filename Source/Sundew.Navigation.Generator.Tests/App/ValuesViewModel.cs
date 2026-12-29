// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValuesViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using Sundew.Base.Collections.Immutable;
using Sundew.Base.Identification;

/// <summary>
/// Has a member of every kind that can be persisted.
/// </summary>
[Route("values")]
public sealed partial class ValuesViewModel : PageViewModel, IRoutable
{
    [Persist]
    private int field;

    [Persist]
    public string Text { get; set; } = "initial";

    [Persist]
    public string? NullableText { get; set; } = "initial";

    [Persist]
    public bool Flag { get; set; }

    [Persist]
    public decimal Number { get; set; }

    [Persist]
    public int? NullableNumber { get; set; } = 7;

    [Persist]
    public Guid Guid { get; set; }

    [Persist]
    public DateOnly Date { get; set; }

    [Persist]
    public TimeSpan Duration { get; set; }

    [Persist]
    public DayOfWeek Day { get; set; }

    [Persist]
    public DayOfWeek? NullableDay { get; set; } = DayOfWeek.Monday;

    [Persist]
    public Sides Sides { get; set; }

    [Persist]
    public Money Price { get; set; } = new(1);

    [Persist]
    public Money? NullablePrice { get; set; } = new Money(1);

    [Persist]
    public Address Address { get; set; } = new("initial");

    [Persist]
    public Address LateAddress { get; set; } = null!;

    [Persist]
    public Address? NullableAddress { get; set; } = new("initial");

    [Persist]
    public Address? MissingAddress { get; set; }

    [Persist]
    public Id? Link { get; set; }

    [Persist]
    public List<int> List { get; set; } = [1];

    [Persist]
    public List<int>? NullableList { get; set; } = [1];

    [Persist]
    public string[] Array { get; set; } = ["initial"];

    [Persist]
    public IReadOnlyList<DayOfWeek> Days { get; set; } = [];

    [Persist]
    public ImmutableArray<int> ImmutableArray { get; set; }

    [Persist]
    public ValueList<int> ValueList { get; set; } = [1];

    [Persist]
    public HashSet<string> Set { get; set; } = ["initial"];

    [Persist]
    public IReadOnlyList<Money> Prices { get; set; } = [];

    [Persist]
    public ObservableCollection<string> Observed { get; } = ["initial"];

    [Persist]
    public Dictionary<string, int> Counts { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [Persist]
    public IReadOnlyDictionary<string, Money> PricesByName { get; set; } = new Dictionary<string, Money>();

    [Persist]
    public Dictionary<int, string> Names { get; } = new() { [1] = "initial" };

#pragma warning disable SA1300 // The name is a keyword on purpose.
    [Persist]
    public string @event { get; set; } = string.Empty;
#pragma warning restore SA1300

    public int GetField() => this.field;

    public void SetField(int value) => this.field = value;
}
