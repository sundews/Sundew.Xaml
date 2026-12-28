// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageCacheTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests;

using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Navigation.Tests.App;
using TUnit.Core;

public class PageCacheTests
{
    [Test]
    public async Task Capacity_When_ItIsReached_Then_ThePageLeftFirstShouldGo()
    {
        var app = new NavigationApp(2);
        var first = await app.OpenOrder(1);
        var second = await app.OpenOrder(2);
        var third = await app.OpenOrder(3);

        await app.OpenOrder(4);

        (first.IsDisposed, second.IsDisposed, third.IsDisposed).Should().Be((true, false, false));
        app.Navigator.Cache.Count.Should().Be(2);
    }

    [Test]
    public async Task Capacity_When_LoweredAtRunTime_Then_PagesShouldGoAtOnceAndComeBackWithTheirState()
    {
        var app = new NavigationApp(int.MaxValue);
        var first = await app.OpenOrder(1);
        first.SelectedTab = 5;
        var second = await app.OpenOrder(2);
        await app.OpenOrder(3);

        app.Navigator.Cache.Capacity = 1;
        (first.IsDisposed, second.IsDisposed).Should().Be((true, false));
        app.Navigator.Cache.Capacity = 0;
        second.IsDisposed.Should().BeTrue();
        await app.Navigator.GoBackAsync(2);

        app.Page<OrderViewModel>().Should().NotBeSameAs(first);
        app.Page<OrderViewModel>().SelectedTab.Should().Be(5);
        app.Page<OrderViewModel>().To[^1].WasRecreated.Should().BeTrue();
    }

    [Test]
    public async Task Capacity_When_RaisedAtRunTime_Then_PagesShouldBeKeptFromThenOn()
    {
        var app = new NavigationApp(0);
        await app.OpenOrder(1);
        app.Navigator.Cache.Capacity = 1;
        var second = await app.OpenOrder(2);
        await app.OpenOrder(3);

        await app.Navigator.GoBackAsync();

        app.Page<OrderViewModel>().Should().BeSameAs(second);
        app.Page<OrderViewModel>().To[^1].WasRecreated.Should().BeFalse();
    }

    [Test]
    public async Task Caching_When_TheRouteDecides_Then_TheCapacityShouldNotMatter()
    {
        var kept = new NavigationApp(0, null, builder => WithCaching(builder, RouteCaching.KeepAlive));
        var never = new NavigationApp(int.MaxValue, null, builder => WithCaching(builder, RouteCaching.Never));

        await kept.Navigator.NavigateAsync<CachedViewModel>();
        await never.Navigator.NavigateAsync<CachedViewModel>();
        var keptPage = kept.Page<CachedViewModel>();
        var neverPage = never.Page<CachedViewModel>();
        await kept.OpenOrders();
        await never.OpenOrders();

        (keptPage.IsDisposed, neverPage.IsDisposed).Should().Be((false, true));
    }

    [Test]
    public async Task View_When_ThePageIsCached_Then_ItShouldBeKeptWithThePage()
    {
        var app = new NavigationApp(1);
        await app.OpenOrder(1);
        var view = new object();
        app.Navigator.CurrentPage!.View = view;
        await app.OpenOrder(2);

        await app.Navigator.GoBackAsync();

        app.Navigator.CurrentPage.View.Should().BeSameAs(view);
    }

    private static NavigationBuilder WithCaching(NavigationBuilder builder, RouteCaching caching)
        => builder.AddRoute("cached", static (scope, _) => new CachedViewModel(scope), caching);

    private sealed class CachedViewModel(INavigationScope scope) : PageViewModel(scope), IRoutable;
}
