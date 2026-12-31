// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationHostTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Maui.Development.Tests.Navigation;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;
using Sundew.Xaml.Development.Tests.Navigation;
using Sundew.Xaml.Navigation;
using TUnit.Core;
using Windows.System;

/// <summary>
/// The pages of a navigator inside a page of MAUI.
/// </summary>
[NotInParallel]
public class NavigationHostTests
{
    [Test]
    [Arguments(10, true)]
    [Arguments(0, false)]
    public Task GoBack_When_PagesAreCachedOrNot_Then_TheViewShouldBeKeptOrCreatedAgain(int cacheCapacity, bool isKept) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(cacheCapacity: cacheCapacity, isInside: true);
        fixture.View<OrdersView>().Height.Should().BeGreaterThan(500);
        await fixture.OpenOrder(1);
        var view = fixture.View<OrderView>();
        NavigationFixture.Named<Entry>(view, "Note").Text = "Fragile";
        NavigationFixture.Named<Picker>(view, "Lines").SelectedIndex = 2;
        await fixture.OpenOrder(2);

        await fixture.Navigator.GoBackAsync();
        await UI.Idle();

        ReferenceEquals(fixture.View<OrderView>(), view).Should().Be(isKept);
        view.IsLoaded.Should().Be(isKept);
        (view.Handler == null).Should().Be(!isKept);
        NavigationFixture.Named<Entry>(fixture.Host, "Note").Text.Should().Be("Fragile");
        NavigationFixture.Named<Picker>(fixture.Host, "Lines").SelectedIndex.Should().Be(2);
        fixture.Navigator.CurrentPage!.Host.Should().BeSameAs(fixture.Host);
    });

    [Test]
    public Task Transition_When_ItEnds_Then_OnlyTheNewPageShouldStay() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(isInside: true);
        fixture.Host.IsAnimated = true;

        // Without waiting for the page to be loaded, since the transition can be over by then.
        await fixture.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1));
        fixture.Views().Should().HaveCount(2);
        ((View)fixture.Host.Children[0]).InputTransparent.Should().BeTrue("a click belongs to the page that is coming");
        await UI.Until(() => fixture.Views().Count == 1);
        await UI.Until(() => fixture.View<OrderView>().IsLoaded);

        ((View)fixture.Host.Children[0]).Opacity.Should().Be(1);
    });

    [Test]
    public Task Transition_When_TheNextNavigationComesBeforeItEnds_Then_OnlyTheNextPageShouldStay() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(isInside: true);
        fixture.Host.IsAnimated = true;
        var orders = fixture.View<OrdersView>();

        for (var orderId = 1; orderId <= 5; orderId++)
        {
            await fixture.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(orderId));
            fixture.Views().Should().HaveCountLessThanOrEqualTo(2);
        }

        await fixture.Navigator.GoBackAsync(5);
        await UI.Until(() => fixture.Views().Count == 1);

        fixture.View<OrdersView>().Should().BeSameAs(orders);
        orders.IsLoaded.Should().BeTrue();
        ((View)fixture.Host.Children[0]).Opacity.Should().Be(1);
        ((View)fixture.Host.Children[0]).InputTransparent.Should().BeFalse();
    });

    [Test]
    public Task Host_When_ItLeavesTheWindowDuringATransition_Then_TheCurrentPageShouldBeThereWhenItReturns() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(isInside: true);
        fixture.Host.IsAnimated = true;
        await fixture.OpenOrder(1);
        var page = (ContentPage)fixture.Window.Page!;

        page.Content = null;
        await UI.Idle();
        fixture.Navigator.CurrentPage!.Host.Should().BeNull();
        await fixture.OpenOrder(2);
        fixture.Navigator.CurrentPage!.View.Should().BeNull("a host that is not on the screen shows nothing");
        page.Content = fixture.Host;
        await UI.Idle();

        ((OrderViewModel)fixture.View<OrderView>().BindingContext).Title.Should().Be("Order 2");
        ((View)fixture.Host.Children[0]).Opacity.Should().Be(1);
    });

    [Test]
    public Task Navigator_When_ItIsReplaced_Then_TheHostShouldFollowTheNewOneOnly() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(isInside: true);
        using var otherSession = NavigationFixture.CreateSession();
        await otherSession.RestoreAsync<WorkspaceViewModel>();

        fixture.Host.Navigator = otherSession.Navigator;
        await UI.Idle();
        await fixture.OpenOrder(1);

        fixture.View<WorkspaceView>().IsLoaded.Should().BeTrue();
        fixture.Host.Navigator = null;
        await UI.Idle();
        fixture.Host.Children.Should().BeEmpty();
    });

    [Test]
    public Task View_When_ItIsAPage_Then_TheCallerShouldHearWhy() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(isInside: true);

        var act = async () => await fixture.Navigator.NavigateAsync<ColorViewModel, ColorParameters>(new ColorParameters("Gray"));

        (await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*is a page, which only a NavigationHostPage can show*");
        fixture.Host.Children.Should().BeEmpty();
    });

    [Test]
    public Task View_When_TheHostAroundItKnowsATemplate_Then_ItShouldBeUsed() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        fixture.HostPage.ViewTemplateSelector = new PlainTemplateSelector();
        await fixture.Navigator.NavigateAsync<WorkspaceViewModel>();
        await UI.Idle();

        await ((WorkspaceViewModel)fixture.Navigator.CurrentPage!.ViewModel).First.NavigateAsync<PlainViewModel>();
        await UI.Until(() => NavigationFixture.Descendants(fixture.View<WorkspaceView>()).Any(x => x.StyleId == "Plain"));

        NavigationFixture.Named<Label>(fixture.View<WorkspaceView>(), "Plain").IsLoaded.Should().BeTrue();
    });
}
