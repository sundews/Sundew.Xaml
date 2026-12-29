// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GeneratedRoutesTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests;

using System;
using System.Globalization;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base.Identification;
using Sundew.Navigation.Generator.Tests.App;

public class GeneratedRoutesTests
{
    [Test]
    public async Task Navigate_When_TheFactoryIsGenerated_Then_TheConstructorShouldGetWhatItAsksFor()
    {
        var app = new TestApp();

        await app.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(42));

        var page = app.Page<OrderViewModel>();
        page.Title.Should().Be("Order 42");
        page.Scope.Entry.Should().Be(app.Navigator.Current);
        page.Navigator.Should().BeSameAs(app.Navigator);
        page.Services.Should().BeSameAs(app.Services);
        page.Optional.Should().BeNull();
        page.PageSize.Should().Be(20);
        app.Services.Requested.Should().Equal(typeof(IOrderService), typeof(IOptionalService));
    }

    [Test]
    public async Task Navigate_When_AServiceIsMissing_Then_TheExceptionShouldNameItAndTheViewModel()
    {
        var navigator = NavigationBuilder.Create(new NoServices()).AddGeneratedRoutes().UseFactory(_ => new CustomViewModel(string.Empty)).Build().Navigator;

        var act = async () => await navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(42));

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage($"{typeof(OrderViewModel)}*{typeof(IOrderService)}*");
    }

    [Test]
    public async Task Navigate_When_TheFactoryIsCustom_Then_ItShouldBeUsed()
    {
        var app = new TestApp();

        await app.Navigator.NavigateAsync(IdRoute.Parse("custom", CultureInfo.InvariantCulture));

        app.Page<CustomViewModel>().Title.Should().Be("custom");
    }

    [Test]
    public void Build_When_TheCustomFactoryIsMissing_Then_AnExceptionShouldNameTheViewModel()
    {
        var act = () => NavigationBuilder.Create(new Services()).AddGeneratedRoutes().Build();

        act.Should().Throw<InvalidOperationException>().WithMessage($"*custom*{typeof(CustomViewModel)}*");
    }

    [Test]
    public async Task CreateView_When_TheRouteHasAView_Then_ItShouldBeCreatedWithServices()
    {
        var app = new TestApp();
        await app.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(42));

        var view = app.Navigator.CurrentPage!.CreateView();

        view.Should().BeOfType<OrderPage>().Which.Orders.Should().BeSameAs(app.Services);
    }

    [Test]
    public async Task CreateView_When_TheRouteHasNoView_Then_ThereShouldBeNone()
    {
        var app = new TestApp();
        await app.Navigator.NavigateAsync<OrdersViewModel>();

        app.Navigator.CurrentPage!.CreateView().Should().BeNull("this assembly does not have [ViewsByConvention]");
    }

    [Test]
    public async Task CreateView_When_AViewIsAddedAfterTheGeneratedOnes_Then_ItShouldTakeTheirPlace()
    {
        var app = new TestApp(null, x => x.AddView<OrderViewModel>(_ => "mine"));
        await app.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(42));

        app.Navigator.CurrentPage!.CreateView().Should().Be("mine");
    }

    private sealed class NoServices : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }
}
