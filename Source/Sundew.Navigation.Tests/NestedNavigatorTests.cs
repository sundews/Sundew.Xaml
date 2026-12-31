// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NestedNavigatorTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests;

using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base.Identification;
using Sundew.Navigation.Tests.App;
using TUnit.Core;

[Arguments(0)]
[Arguments(int.MaxValue)]
public class NestedNavigatorTests(int cacheCapacity)
{
    private readonly NavigationApp app = new(cacheCapacity);

    [Test]
    public async Task GoBackAsync_When_TheOuterPageWasLeft_Then_TheNestedHistoryShouldBeBack()
    {
        var tabs = await this.OpenShell();
        await tabs.NavigateAsync<OrdersViewModel>();
        await tabs.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(7));
        ((OrderViewModel)tabs.CurrentPage!.ViewModel).SelectedTab = 4;
        await tabs.NavigateAsync<OrdersViewModel>();
        await tabs.GoBackAsync();
        await this.app.OpenOrders();

        await this.app.Navigator.GoBackAsync();

        var restored = this.app.Page<ShellViewModel>().Tabs;
        NavigationApp.Describe(restored).Should().Be("orders#Filter= [order?OrderId=7&ReadOnly=False#SelectedTab=4&Lines=(SelectedLineId=0&ScrollOffset=0)] orders#Filter=");
        var order = (OrderViewModel)restored.CurrentPage!.ViewModel;
        order.SelectedTab.Should().Be(4);
        order.To[^1].Mode.Should().Be(NavigationMode.Back);
    }

    [Test]
    public async Task OnNavigatedTo_When_TheShellIsShownAgain_Then_ItsNestedPagesShouldBeRestoredBeforeIt()
    {
        var tabs = await this.OpenShell();
        await tabs.NavigateAsync<OrdersViewModel>();
        await this.app.OpenOrders();
        string? seen = null;
        ShellViewModel.WhenCreated = shell => shell.WhenShown = _ => seen = shell.Tabs.Current?.Id.Source.Name;
        this.app.Navigator.BackStack.Should().HaveCount(1);

        try
        {
            await this.app.Navigator.GoBackAsync();
        }
        finally
        {
            ShellViewModel.WhenCreated = null;
        }

        seen.Should().Be(cacheCapacity == 0 ? "orders" : null, "a cached shell is not created again");
        this.app.Page<ShellViewModel>().Tabs.Current!.Id.Source.Name.Should().Be("orders");
    }

    [Test]
    public async Task NavigateAsync_When_ANestedPageRefuses_Then_TheOuterPageShouldStay()
    {
        var tabs = await this.OpenShell();
        await tabs.NavigateAsync<OrdersViewModel>();
        ((OrdersViewModel)tabs.CurrentPage!.ViewModel).CanLeave = (_, _) => ValueTask.FromResult(false);

        var result = await this.app.Navigator.NavigateAsync<OrdersViewModel>();

        result.Should().Be(new NavigationResult.Refused(tabs.Current!));
        this.app.Navigator.CurrentPage!.ViewModel.Should().BeOfType<ShellViewModel>();
    }

    [Test]
    public async Task NavigateAsync_When_TheOwnerWasLeft_Then_ItShouldBeSuperseded()
    {
        var tabs = await this.OpenShell();
        await this.app.OpenOrders();

        (await tabs.NavigateAsync<OrdersViewModel>()).Should().Be(new NavigationResult.Superseded());
    }

    [Test]
    public async Task NavigateAsync_When_TheOwnerIsLeftWhileANestedPageDecides_Then_ItShouldBeSuperseded()
    {
        var tabs = await this.OpenShell();
        await tabs.NavigateAsync<OrdersViewModel>();
        var nested = (OrdersViewModel)tabs.CurrentPage!.ViewModel;
        var answer = new TaskCompletionSource<bool>();
        nested.CanLeave = (_, _) => new ValueTask<bool>(answer.Task);
        var navigating = tabs.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1)).AsTask();
        nested.CanLeave = (_, _) => ValueTask.FromResult(true);

        await this.app.OpenOrders();
        answer.SetResult(true);

        (await navigating).Should().Be(new NavigationResult.Superseded());
    }

    [Test]
    public async Task NavigateAsync_When_TheNestedNavigatorIsUsedInTheConstructor_Then_ItShouldThrow()
    {
        ShellViewModel.WhenCreated = shell => _ = shell.Tabs.NavigateAsync<OrdersViewModel>();
        try
        {
            var navigate = async () => await this.app.Navigator.NavigateAsync<ShellViewModel>();

            await navigate.Should().ThrowAsync<InvalidOperationException>().WithMessage("*OnNavigatedTo*");
        }
        finally
        {
            ShellViewModel.WhenCreated = null;
        }
    }

    [Test]
    public async Task GoBackAsync_When_ANestedNavigatorCanGoBack_Then_TheInnermostShouldGoFirst()
    {
        await this.app.OpenOrders();
        var tabs = await this.OpenShell();
        await tabs.NavigateAsync<OrdersViewModel>();
        await tabs.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1));

        (await this.app.Session.GoBackAsync()).Should().BeTrue();
        tabs.Current!.Id.Source.Name.Should().Be("orders");
        (await this.app.Session.GoBackAsync()).Should().BeTrue();
        this.app.Navigator.Current!.Id.Source.Name.Should().Be("orders");
        this.app.Session.CanGoBack.Should().BeFalse();
        (await this.app.Session.GoBackAsync()).Should().BeFalse();
    }

    [Test]
    public async Task HandlesBack_When_False_Then_TheOuterNavigatorShouldGoBack()
    {
        await this.app.OpenOrders();
        var tabs = await this.OpenShell();
        await tabs.NavigateAsync<OrdersViewModel>();
        await tabs.NavigateAsync<OrdersViewModel>();
        tabs.HandlesBack = false;

        await this.app.Session.GoBackAsync();

        this.app.Navigator.Current!.Id.Source.Name.Should().Be("orders");
    }

    [Test]
    public async Task NavigateAsync_When_TheRouteGoesThroughANestedNavigator_Then_EachPageShouldBeShownWhereItBelongs()
    {
        var link = IdRoute.Parse("shell>orders>order?OrderId=42", CultureInfo.InvariantCulture);

        await this.app.Navigator.NavigateAsync(link);

        NavigationApp.Describe(this.app.Navigator).Should().Be("[shell]");
        var shell = this.app.Page<ShellViewModel>();
        NavigationApp.Describe(shell.Tabs).Should().Be("orders#Filter= [order?OrderId=42]");
        ((OrderViewModel)shell.Tabs.CurrentPage!.ViewModel).Parameters.Should().Be(new OrderParameters(42));

        // The shell is shown already, so it is kept.
        await this.app.Navigator.NavigateAsync(IdRoute.Parse("shell>order?OrderId=43", CultureInfo.InvariantCulture));
        this.app.Page<ShellViewModel>().Should().BeSameAs(shell);
        shell.Tabs.BackStack.Should().HaveCount(2);
        ((OrderViewModel)shell.Tabs.CurrentPage!.ViewModel).Parameters.Should().Be(new OrderParameters(43));
    }

    [Test]
    public async Task NavigateAsync_When_TheFirstNestedNavigatorIsNotShown_Then_TheRouteShouldGoOnInTheOneThatIs()
    {
        var tabs = await this.OpenShell();
        var second = this.app.Page<ShellViewModel>().Scope.CreateNavigator("second");
        tabs.HandlesBack = false;

        await this.app.Navigator.NavigateAsync(IdRoute.Parse("shell>orders", CultureInfo.InvariantCulture));

        second.Current!.Id.Source.Name.Should().Be("orders");
        tabs.Current.Should().BeNull();
        this.app.Navigator.CurrentPage!.Navigators.Should().Equal(tabs, second);
    }

    [Test]
    public async Task CreateNavigator_When_TheNameIsUsedTwice_Then_ItShouldThrow()
    {
        await this.OpenShell();

        var create = () => this.app.Page<ShellViewModel>().Scope.CreateNavigator("tabs");

        create.Should().Throw<ArgumentException>();
    }

    [Test]
    public async Task CreateNavigator_When_ItIsCreatedLate_Then_ItShouldStillGetItsSavedPages()
    {
        var orders = await this.app.OpenOrders();
        await orders.Scope.CreateNavigator("details").NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(3));
        await this.app.OpenOrder(1);
        this.app.Navigator.Cache.Capacity = 0;
        await this.app.Navigator.GoBackAsync();
        await this.app.Navigator.GoForwardAsync();
        await this.app.Navigator.GoBackAsync();

        var details = this.app.Page<OrdersViewModel>().Scope.CreateNavigator("details");

        details.Current!.Id.Arguments!.Items.First().ValueId.ToString().Should().Be("3");
    }

    private async Task<INavigator> OpenShell()
    {
        await this.app.Navigator.NavigateAsync<ShellViewModel>();
        return this.app.Page<ShellViewModel>().Tabs;
    }
}
