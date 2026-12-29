// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GeneratedParametersTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base.Identification;
using Sundew.Navigation.Generator.Tests.App;

public class GeneratedParametersTests
{
    [Test]
    [Arguments(null)]
    [Arguments("a & b, (c) = #1 > ^null")]
    public async Task Navigate_When_ParametersAreGenerated_Then_TheEntryShouldBeWhatTheHandWrittenFormGives(string? note)
    {
        var app = new TestApp();
        await app.Navigator.NavigateAsync<HandWrittenOrderViewModel, HandWrittenOrderParameters>(new HandWrittenOrderParameters(42, true, note));
        var handWritten = app.Entry;

        await app.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(42, true, note));

        app.Entry.Should().Be(handWritten.Replace("hand-written", "order"));
        app.Entry.Should().StartWith("order?OrderId=42&ReadOnly=True&Note=");
        app.Page<OrderViewModel>().Parameters.Should().Be(new OrderParameters(42, true, note));
    }

    [Test]
    public async Task Navigate_When_ALinkLeavesOutWhatHasADefault_Then_TheDefaultShouldBeUsed()
    {
        var app = new TestApp();

        await app.Navigator.NavigateAsync(IdRoute.Parse("order?OrderId=42", CultureInfo.InvariantCulture));

        app.Page<OrderViewModel>().Parameters.Should().Be(new OrderParameters(42));
    }

    [Test]
    [Arguments("order")]
    [Arguments("order?ReadOnly=True")]
    [Arguments("order?OrderId=^null")]
    [Arguments("order?OrderId=x")]
    [Arguments("order?42")]
    public async Task Navigate_When_ALinkHasNoUsableRequiredParameter_Then_TheResultShouldSayThatParametersAreInvalid(string link)
    {
        var app = new TestApp();

        var result = await app.Navigator.NavigateAsync(IdRoute.Parse(link, CultureInfo.InvariantCulture));

        result.Should().BeOfType<NavigationResult.InvalidParameters>().Which.Error.Should().BeOfType<FormatException>();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Restart_When_ParametersHaveEveryKindOfValue_Then_TheyShouldBeTheSame(bool hasValues)
    {
        var app = new TestApp();
        var parameters = hasValues
            ? new SearchParameters("a&b", DayOfWeek.Friday, 3, new Money(12.5m, "DKK"), new Address("Main (st)") { City = "Bern" }, ["x", "y,z"], new Dictionary<string, int> { ["a"] = 1 }, 9) { Until = DayOfWeek.Monday, Language = "da" }
            : new SearchParameters(string.Empty, DayOfWeek.Sunday, null, new Money(0), null, [], new Dictionary<string, int>(), 0) { Until = null, Language = string.Empty };
        await app.Navigator.NavigateAsync<SearchViewModel, SearchParameters>(parameters);

        var restarted = await app.Restart();

        restarted.Page<SearchViewModel>().Parameters.Should().BeEquivalentTo(parameters, x => x.ComparingByMembers<SearchParameters>());
    }

    [Test]
    public async Task Navigate_When_OnlyWhatIsRequiredIsGiven_Then_TheRestShouldBeEmptyOrDefault()
    {
        var app = new TestApp();

        var result = await app.Navigator.NavigateAsync(IdRoute.Parse("search?Text=a&Day=Friday&MaxPrice=(Amount=2)&Language=da", CultureInfo.InvariantCulture));

        result.Should().BeOfType<NavigationResult.Navigated>();
        app.Page<SearchViewModel>().Parameters.Should().BeEquivalentTo(
            new SearchParameters("a", DayOfWeek.Friday, null, new Money(2), null, [], new Dictionary<string, int>()) { Language = "da" },
            x => x.ComparingByMembers<SearchParameters>());
    }

    [Test]
    public void From_When_TheCultureWritesNumbersDifferently_Then_TheValueShouldBeTheSame()
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");
        try
        {
            IValueIdentifiable price = new Money(12.5m);

            var id = price.GetId(ValueIdOptions.InvariantWithoutTypeMetadata);

            id.ToString().Should().Be("(Amount=12.5&Currency=CHF)");
            id.ToValue(default(Money)).Should().Be(price);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }
}
