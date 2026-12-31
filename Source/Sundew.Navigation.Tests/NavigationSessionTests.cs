// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationSessionTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base.Identification;
using Sundew.Navigation.Tests.App;
using TUnit.Core;

public class NavigationSessionTests
{
    [Test]
    [Arguments(0)]
    [Arguments(int.MaxValue)]
    public async Task RestoreAsync_When_ASessionWasSaved_Then_TheRestoredOneShouldEqualIt(int cacheCapacity)
    {
        var app = new NavigationApp(cacheCapacity);
        (await app.OpenOrders()).Filter = "a & b, \"c\" > d#e æøå";
        await app.Navigator.NavigateAsync<ShellViewModel>();
        var tabs = app.Page<ShellViewModel>().Tabs;
        await tabs.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(7, true));
        ((OrderViewModel)tabs.CurrentPage!.ViewModel).Lines.ScrollOffset = 310.5;
        _ = tabs.NavigateForResultAsync<ColorPickerViewModel, PickedColor, PickedColor>(new PickedColor("blue")).AsTask();
        await app.OpenOrder(9);
        await app.Navigator.GoBackAsync();

        var restarted = await app.Restart(cacheCapacity);

        var saved = app.Store.Session;
        NavigationApp.Describe(restarted.Navigator).Should().Be(NavigationApp.Describe(app.Navigator));
        await restarted.Session.SaveAsync();
        restarted.Store.Session.Should().Be(saved);
        var restoredTabs = restarted.Page<ShellViewModel>().Tabs;
        restoredTabs.CurrentPage!.ViewModel.Should().BeOfType<ColorPickerViewModel>().Which.To[^1].Mode.Should().Be(NavigationMode.Restored);
        await restarted.Navigator.GoBackAsync();
        restarted.Page<OrdersViewModel>().Filter.Should().Be("a & b, \"c\" > d#e æøå");
    }

    [Test]
    public async Task SaveAsync_Then_TheSessionShouldBeReadableText()
    {
        var app = new NavigationApp(0);
        await app.OpenOrder(42);

        await app.Session.SaveAsync();

        app.Store.Session.Should().Be("""{"version":1,"lastKey":1,"navigator":{"name":"root","index":0,"entries":[{"key":1,"id":"order?OrderId=42&ReadOnly=False#SelectedTab=0&Lines=(SelectedLineId=0&ScrollOffset=0)"}]}}""");
    }

    [Test]
    public async Task RestoreAsync_Then_OnlyTheCurrentPageShouldBeCreated()
    {
        var app = new NavigationApp(int.MaxValue);
        await app.OpenOrder(1);
        await app.OpenOrder(2);
        await app.OpenOrder(3);
        await app.Session.SaveAsync();
        var created = new List<int>();
        var restarted = new NavigationApp(int.MaxValue, app.Store, builder => builder.UseFactory<OrderViewModel, OrderParameters>((parameters, scope) =>
        {
            created.Add(parameters.OrderId);
            return new OrderViewModel(parameters, scope);
        }));

        var result = await restarted.Session.RestoreAsync<OrdersViewModel>();

        result.Should().Be(new RestoreResult.Restored(restarted.Navigator.Current!));
        created.Should().Equal(3);
        await restarted.OpenOrder(4);
        restarted.Navigator.Current!.Key.Number.Should().Be(4, "keys go on from the saved session");
    }

    [Test]
    public async Task RestoreAsync_When_ALinkIsOpenedMeanwhile_Then_TheLinkShouldWin()
    {
        var app = new NavigationApp(0);
        await app.OpenOrder(1);
        await app.Session.SaveAsync();
        var loading = new TaskCompletionSource();
        app.Store.Loading = loading.Task;
        var restarted = new NavigationApp(0, app.Store);
        var restoring = restarted.Session.RestoreAsync<OrdersViewModel>().AsTask();

        await restarted.OpenOrder(2);
        loading.SetResult();

        (await restoring).Should().Be(new RestoreResult.Started(new NavigationResult.Navigated(restarted.Navigator.Current!)));
        NavigationApp.Describe(restarted.Navigator).Should().Be("[order?OrderId=2&ReadOnly=False]");
    }

    [Test]
    public async Task RestoreAsync_When_NothingWasSaved_Then_TheStartPageShouldBeShown()
    {
        var app = new NavigationApp(0);

        var result = await app.Session.RestoreAsync<OrderViewModel, OrderParameters>(new OrderParameters(5));

        result.Should().Be(new RestoreResult.Started(new NavigationResult.Navigated(app.Navigator.Current!)));
        app.Page<OrderViewModel>().Parameters.OrderId.Should().Be(5);
    }

    [Test]
    [Arguments("not json")]
    [Arguments("null")]
    [Arguments("{}")]
    [Arguments("""{"version":2,"lastKey":1,"navigator":{"name":"root","index":0,"entries":[{"key":1,"id":"order?OrderId=1"}]}}""")]
    [Arguments("""{"version":1,"lastKey":1,"navigator":{"name":"root","index":4,"entries":[{"key":1,"id":"order?OrderId=1"}]}}""")]
    [Arguments("""{"version":1,"lastKey":1,"navigator":{"name":"root","index":0,"entries":[{"key":1,"id":"order?OrderId=many"}]}}""")]
    [Arguments("""{"version":1,"lastKey":1,"navigator":{"name":"root","index":0,"entries":[{"key":1,"id":"?("}]}}""")]
    [Arguments("""{"version":1,"lastKey":1,"navigator":{"name":"root","index":0,"entries":[{"key":1,"id":"failing"}]}}""")]
    public async Task RestoreAsync_When_TheSessionCannotBeRestored_Then_TheStartPageShouldBeShownWithTheReason(string session)
    {
        var app = new NavigationApp(0, new MemoryStore { Session = session });

        var result = await app.Session.RestoreAsync<OrdersViewModel>();

        result.Should().BeOfType<RestoreResult.Recovered>().Which.Error.Should().NotBeNull();
        NavigationApp.Describe(app.Navigator).Should().Be("[orders]");
        await app.OpenOrder(1);
        app.Navigator.BackStack.Should().HaveCount(1);
    }

    [Test]
    public async Task RestoreAsync_When_ARouteNoLongerExists_Then_TheOtherEntriesShouldBeRestored()
    {
        var app = new NavigationApp(0, new MemoryStore { Session = """{"version":1,"lastKey":3,"navigator":{"name":"root","index":2,"entries":[{"key":1,"id":"removed"},{"key":2,"id":"order?OrderId=1"},{"key":3,"id":"removed"}]}}""" });

        var result = await app.Session.RestoreAsync<OrdersViewModel>();

        result.Should().BeOfType<RestoreResult.Restored>();
        NavigationApp.Describe(app.Navigator).Should().Be("[order?OrderId=1]");
    }

    [Test]
    public async Task RestoreAsync_When_TheRouteOfTheFirstPageNoLongerExists_Then_TheNextOneShouldBeShown()
    {
        var app = new NavigationApp(0, new MemoryStore { Session = """{"version":1,"lastKey":2,"navigator":{"name":"root","index":0,"entries":[{"key":1,"id":"removed"},{"key":2,"id":"order?OrderId=1"}]}}""" });

        (await app.Session.RestoreAsync<OrdersViewModel>()).Should().BeOfType<RestoreResult.Restored>();

        NavigationApp.Describe(app.Navigator).Should().Be("[order?OrderId=1]");
    }

    [Test]
    public async Task RestoreAsync_When_OnlyRemovedRoutesWereSaved_Then_TheStartPageShouldBeShown()
    {
        var app = new NavigationApp(0, new MemoryStore { Session = """{"version":1,"lastKey":1,"navigator":{"name":"root","index":0,"entries":[{"key":1,"id":"removed"}]}}""" });

        (await app.Session.RestoreAsync<OrdersViewModel>()).Should().BeOfType<RestoreResult.Started>();

        NavigationApp.Describe(app.Navigator).Should().Be("[orders]");
    }

    [Test]
    public async Task RestoreAsync_When_TheAppIsOpenedWithALink_Then_TheLinkShouldOnlyBeUsedIfNothingWasSaved()
    {
        var link = IdRoute.Parse("order?OrderId=5", null);
        var first = new NavigationApp(0);
        (await first.Session.RestoreAsync(link)).Should().BeOfType<RestoreResult.Started>();
        await first.OpenOrders();
        await first.Session.SaveAsync();

        var second = new NavigationApp(0, first.Store);
        var result = await second.Session.RestoreAsync(link);

        NavigationApp.Describe(first.Navigator).Should().StartWith("order?OrderId=5").And.EndWith("[orders]");
        result.Should().BeOfType<RestoreResult.Restored>();
        second.Navigator.Current!.Id.Source.Name.Should().Be("orders");
    }

    [Test]
    public async Task RestoreAsync_When_TheLinkIsUnknown_Then_NoPageShouldBeShown()
    {
        var app = new NavigationApp(0);

        var result = await app.Session.RestoreAsync(IdRoute.Parse("nowhere", null));

        result.Should().BeOfType<RestoreResult.Started>().Which.Result.Should().BeOfType<NavigationResult.UnknownRoute>();
        app.Navigator.Current.Should().BeNull();
    }

    [Test]
    public async Task SaveAsync_When_NoPageIsShown_Then_TheSavedSessionShouldStay()
    {
        var app = new NavigationApp(0, new MemoryStore { Session = "saved before" });

        await app.Session.SaveAsync();

        app.Store.Session.Should().Be("saved before");
    }

    [Test]
    public async Task Dispose_Then_AllViewModelsShouldBeReleased()
    {
        var app = new NavigationApp(int.MaxValue);
        var order = await app.OpenOrder(1);
        await app.Navigator.NavigateAsync<ShellViewModel>();
        var shell = app.Page<ShellViewModel>();
        await shell.Tabs.NavigateAsync<OrdersViewModel>();
        var nested = (OrdersViewModel)shell.Tabs.CurrentPage!.ViewModel;

        app.Session.Dispose();

        (order.IsDisposed, shell.IsDisposed, nested.IsDisposed).Should().Be((true, true, true));
        (await app.Navigator.NavigateAsync<OrdersViewModel>()).Should().Be(new NavigationResult.Superseded());
    }

    [Test]
    public void Build_When_RoutesOrFactoriesDoNotFit_Then_ItShouldThrow()
    {
        var twice = () => new NavigationApp(0, null, builder => builder.AddRoute("orders", static (_, _) => new OtherViewModel()));
        var badName = () => new NavigationApp(0, null, builder => builder.AddRoute("a?b=1", static (_, _) => new OtherViewModel()));
        var noRoute = () => new NavigationApp(0, null, builder => builder.UseFactory(static _ => new OtherViewModel()));

        twice.Should().Throw<ArgumentException>();
        badName.Should().Throw<ArgumentException>();
        noRoute.Should().Throw<InvalidOperationException>();
    }

    [Test]
    public async Task AddRoute_When_TheNameHasAPath_Then_ItShouldBeFoundInALink()
    {
        var app = new NavigationApp(0, null, builder => builder.AddRoute("orders/archive", static (_, _) => new OtherViewModel()));

        await app.Navigator.NavigateAsync(Sundew.Base.Identification.IdRoute.Parse("orders/archive", null));

        app.Page<OtherViewModel>().Should().NotBeNull();
    }

    private sealed class OtherViewModel : IRoutable;
}
