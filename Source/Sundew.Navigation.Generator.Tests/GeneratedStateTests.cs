// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GeneratedStateTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base.Identification;
using Sundew.Navigation.Generator.Tests.App;

public class GeneratedStateTests
{
    [Test]
    public async Task Leave_When_StateIsGenerated_Then_TheEntryShouldBeWhatTheHandWrittenFormGives()
    {
        var app = new TestApp();
        await app.Navigator.NavigateAsync<HandWrittenOrderViewModel, HandWrittenOrderParameters>(new HandWrittenOrderParameters(42));
        var handWritten = app.Page<HandWrittenOrderViewModel>();
        (handWritten.SelectedTab, handWritten.Lines.SelectedLineId, handWritten.Lines.ScrollOffset) = (2, 7, 310.5);
        await app.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(42));
        var generated = app.Page<OrderViewModel>();
        (generated.SelectedTab, generated.Lines.SelectedLineId, generated.Lines.ScrollOffset) = (2, 7, 310.5);

        await app.Navigator.NavigateAsync<OrdersViewModel>();

        var entries = app.Navigator.BackStack.Select(x => x.Id.ToString()).ToList();
        entries[1].Should().Be("order?OrderId=42&ReadOnly=False&Note=^null#SelectedTab=2&Lines=(SelectedLineId=7&ScrollOffset=310.5)");
        entries[0].Should().Be(entries[1].Replace("order?", "hand-written?"));
    }

    [Test]
    public async Task GoBack_When_ThePageWasNotKept_Then_ItsStateShouldBeBack()
    {
        var app = new TestApp();
        await app.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(42));
        app.Page<OrderViewModel>().SelectedTab = 2;
        app.Page<OrderViewModel>().Lines.ScrollOffset = 310.5;
        await app.Navigator.NavigateAsync<OrdersViewModel>();

        await app.Navigator.GoBackAsync();

        app.Page<OrderViewModel>().Context!.WasRecreated.Should().BeTrue();
        app.Page<OrderViewModel>().SelectedTab.Should().Be(2);
        app.Page<OrderViewModel>().Lines.ScrollOffset.Should().Be(310.5);
    }

    [Test]
    public async Task Restart_When_EveryKindOfMemberHasAValue_Then_TheValuesShouldBeTheSame()
    {
        var app = new TestApp();
        await app.Navigator.NavigateAsync<ValuesViewModel>();
        var page = app.Page<ValuesViewModel>();
        page.ScrollLine = 12;
        page.SetField(3);
        page.Text = "a=1&(b),[c]#d>e^f\"'\n";
        page.NullableText = string.Empty;
        page.Flag = true;
        page.Number = 1234.5m;
        page.NullableNumber = -1;
        page.Guid = Guid.NewGuid();
        page.Date = new DateOnly(2026, 12, 27);
        page.Duration = TimeSpan.FromTicks(123456789);
        page.Day = DayOfWeek.Friday;
        page.NullableDay = DayOfWeek.Sunday;
        page.Sides = Sides.Left | Sides.Right;
        page.Price = new Money(2.5m, "DKK");
        page.NullablePrice = new Money(3);
        page.Address = new Address("Main") { City = "Bern" };
        page.LateAddress = new Address("Late");
        page.NullableAddress = new Address("Side");
        page.MissingAddress = new Address("Found") { City = "Thun" };
        page.Link = Id.Parse("order?OrderId=42#Tab=1", CultureInfo.InvariantCulture);
        page.List = [1, 2, 3];
        page.NullableList = [];
        page.Array = ["a", "b,c", string.Empty];
        page.Days = [DayOfWeek.Monday, DayOfWeek.Friday];
        page.ImmutableArray = [4, 5];
        page.ValueList = [6, 7];
        page.Set = ["x", "y"];
        page.Prices = [new Money(1), new Money(2, "EUR")];
        page.Observed.Clear();
        page.Observed.Add("observed");
        page.Counts["A"] = 1;
        page.PricesByName = new Dictionary<string, Money> { ["a & b"] = new(4) };
        page.Names.Clear();
        page.Names[2] = "two";
        page.@event = "event";

        var restarted = (await app.Restart()).Page<ValuesViewModel>();

        restarted.Should().NotBeSameAs(page);
        restarted.Should().BeEquivalentTo(page);
        restarted.GetField().Should().Be(3);
        restarted.Counts.Should().ContainKey("a", "the comparer of the dictionary is kept");
    }

    [Test]
    public async Task Restart_When_ValuesWereSetToNullOrEmpty_Then_TheInitialValuesShouldNotComeBack()
    {
        var app = new TestApp();
        await app.Navigator.NavigateAsync<ValuesViewModel>();
        var page = app.Page<ValuesViewModel>();
        page.NullableText = null;
        page.NullableNumber = null;
        page.NullableDay = null;
        page.NullablePrice = null;
        page.NullableAddress = null;
        page.NullableList = null;
        page.List.Clear();
        page.Array = [];
        page.Set.Clear();
        page.ValueList = [];
        page.Observed.Clear();
        page.Names.Clear();

        var restarted = (await app.Restart()).Page<ValuesViewModel>();

        restarted.Should().BeEquivalentTo(page, x => x.Excluding(y => y.ImmutableArray));
        restarted.ImmutableArray.Should().Equal(Enumerable.Empty<int>());
    }

    [Test]
    public void RestoreState_When_NothingWasSaved_Then_TheInitialValuesShouldStay()
    {
        var page = new ValuesViewModel();
        var (observed, names) = (page.Observed, page.Names);

        page.RestoreState(new ValueIdBuilder(typeof(ValuesViewModel), ValueIdOptions.InvariantWithoutTypeMetadata).Build(), CultureInfo.InvariantCulture);

        page.Should().BeEquivalentTo(new ValuesViewModel(), x => x.Excluding(y => y.ImmutableArray));
        page.ImmutableArray.IsDefault.Should().BeTrue();
        page.Observed.Should().BeSameAs(observed);
        page.Names.Should().BeSameAs(names);
    }

    [Test]
    public void RestoreState_When_AnEnumCannotBeRead_Then_AFormatExceptionShouldBeThrown()
    {
        var page = new ValuesViewModel();
        var state = ValueId.Parse("(Day=Someday)", CultureInfo.InvariantCulture);

        var act = () => page.RestoreState(state, CultureInfo.InvariantCulture);

        act.Should().Throw<FormatException>().WithMessage("*Someday*DayOfWeek*");
    }
}
