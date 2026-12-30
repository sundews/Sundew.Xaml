// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationHostPageTests.cs" company="Sundews">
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
/// The pages of a navigator as pages of MAUI.
/// </summary>
[NotInParallel]
public class NavigationHostPageTests
{
    [Test]
    public Task Navigator_When_ItHasAPage_Then_ItsViewShouldBeShownWithTheViewModel() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();

        var view = fixture.View<OrdersView>();
        view.BindingContext.Should().BeSameAs(fixture.Navigator.CurrentPage!.ViewModel);
        view.IsLoaded.Should().BeTrue();
        view.Height.Should().BeGreaterThan(500);
        fixture.HostPage.CurrentPage.Title.Should().Be("Orders");
        fixture.Stack.Should().HaveCount(1);
        fixture.Navigator.CurrentPage.Host.Should().BeSameAs(fixture.HostPage);
    });

    [Test]
    public Task View_When_ItIsAPage_Then_ItShouldBeOnTheStackItself() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        var order = await fixture.OpenOrder(1);

        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.HostPage.CurrentPage, "PickColor"));
        fixture.HostPage.CurrentPage.Should().BeOfType<ColorView>();
        fixture.HostPage.CurrentPage.Title.Should().Be("Pick a color");
        await NavigationFixture.Click(NavigationFixture.Descendants(fixture.HostPage.CurrentPage).OfType<Button>().First());

        order.Color.Should().Be("Crimson");
        fixture.HostPage.CurrentPage.Title.Should().Be("Order 1");
        fixture.Stack.Should().HaveCount(2);
    });

    [Test]
    [Arguments(10, true)]
    [Arguments(0, false)]
    public Task GoBack_When_PagesAreCachedOrNot_Then_TheViewShouldBeKeptOrCreatedAgain(int cacheCapacity, bool isKept) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(cacheCapacity: cacheCapacity);
        await fixture.OpenOrder(1);
        var view = fixture.View<OrderView>();
        NavigationFixture.Named<Entry>(view, "Note").Text = "Fragile";
        NavigationFixture.Named<Picker>(view, "Lines").SelectedIndex = 2;
        await fixture.OpenOrder(2);
        NavigationFixture.Named<Entry>(fixture.HostPage.CurrentPage, "Note").Text.Should().BeNullOrEmpty();
        await fixture.OpenOrder(3);

        await fixture.Navigator.GoBackAsync();
        await fixture.Navigator.GoBackAsync();
        await UI.Idle();

        ReferenceEquals(fixture.View<OrderView>(), view).Should().Be(isKept);
        fixture.Stack.Should().HaveCount(2);
        var page = fixture.HostPage.CurrentPage;
        page.Title.Should().Be("Order 1");
        NavigationFixture.Named<Entry>(page, "Note").Text.Should().Be("Fragile");
        NavigationFixture.Named<Picker>(page, "Lines").SelectedIndex.Should().Be(2);
        fixture.View<OrderView>().IsLoaded.Should().BeTrue();
    });

    [Test]
    public Task GoBack_When_NoPagesAreKept_Then_ThePageBelowShouldShowTheNewViewModel() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(cacheCapacity: 0);
        var first = await fixture.OpenOrder(1);
        first.Note = "Fragile";
        var view = fixture.View<OrderView>();
        await fixture.OpenOrder(2);
        fixture.Stack.Select(x => ((ContentPage)x).Content).Should().Contain(view, "it is seen while swiping back");

        await fixture.Navigator.GoBackAsync();
        await UI.Idle();

        fixture.View<OrderView>().Should().BeSameAs(view);
        view.BindingContext.Should().NotBeSameAs(first).And.BeSameAs(fixture.Navigator.CurrentPage!.ViewModel);
        NavigationFixture.Named<Entry>(view, "Note").Text.Should().Be("Fragile");
        NavigationFixture.Named<Entry>(view, "Note").Text = "Heavy";
        first.Note.Should().Be("Fragile");
    });

    [Test]
    [Arguments(0, false)]
    [Arguments(0, true)]
    [Arguments(10, false)]
    [Arguments(10, true)]
    public Task Stack_When_NavigatedInEveryWay_Then_ItShouldBeInStep(int cacheCapacity, bool isAnimated) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(cacheCapacity: cacheCapacity);
        fixture.HostPage.IsAnimated = isAnimated;
        for (var orderId = 1; orderId <= 4; orderId++)
        {
            await fixture.OpenOrder(orderId);
            await InStep("Order " + orderId);
        }

        await fixture.Navigator.GoBackAsync(2);
        await InStep("Order 2");
        await fixture.Navigator.GoForwardAsync();
        await InStep("Order 3");
        await fixture.Navigator.NavigateAsync<ColorViewModel, ColorParameters>(new ColorParameters("Gray"), NavigationOptions.ReplaceCurrent);
        await InStep("Pick a color");
        await fixture.Navigator.GoBackAsync();
        await InStep("Order 2");
        await fixture.Navigator.GoForwardAsync();
        await InStep("Pick a color");
        await fixture.Navigator.NavigateAsync<OrdersViewModel>(NavigationOptions.ClearHistory);
        await InStep("Orders");
        await fixture.OpenOrder(5);
        await InStep("Order 5");

        async Task InStep(string title)
        {
            await UI.Until(() => fixture.HostPage.CurrentPage.Title == title && fixture.Stack.Count == fixture.Navigator.BackStack.Count + 1);
            fixture.HostPage.CurrentPage.Title.Should().Be(title);
            fixture.Stack.Should().HaveCount(fixture.Navigator.BackStack.Count + 1);
            await UI.Until(() => fixture.HostPage.CurrentPage.IsLoaded);
            fixture.HostPage.CurrentPage.IsLoaded.Should().BeTrue();
        }
    });

    [Test]
    public Task Stack_When_NavigatedOnBeforeATransitionEnds_Then_ItShouldEndUpWhereTheNavigatorIs() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        fixture.HostPage.IsAnimated = true;

        for (var orderId = 1; orderId <= 5; orderId++)
        {
            await fixture.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(orderId));
        }

        await fixture.Navigator.GoBackAsync();
        await fixture.Navigator.GoBackAsync();
        await UI.Until(() => fixture.Stack.Count == 4 && fixture.HostPage.CurrentPage.Title == "Order 3");

        fixture.Stack.Select(x => x.Title).Should().Equal("Orders", "Order 1", "Order 2", "Order 3");
        fixture.View<OrderView>().IsLoaded.Should().BeTrue();
    });

    [Test]
    [Arguments(0)]
    [Arguments(10)]
    public Task Pop_When_ThePlatformHasDoneIt_Then_TheNavigatorShouldFollow(int cacheCapacity) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(cacheCapacity: cacheCapacity);
        await fixture.OpenOrder(1);
        await fixture.OpenOrder(2);
        await fixture.OpenOrder(3);

        await fixture.HostPage.PopAsync(false);
        await UI.Idle();
        fixture.Navigator.CurrentPage!.ViewModel.Should().BeOfType<OrderViewModel>().Which.Title.Should().Be("Order 2");
        fixture.View<OrderView>().BindingContext.Should().BeSameAs(fixture.Navigator.CurrentPage.ViewModel);
        fixture.Navigator.ForwardStack.Should().HaveCount(1);
        await fixture.HostPage.PopToRootAsync(false);
        await UI.Idle();

        fixture.View<OrdersView>().BindingContext.Should().BeSameAs(fixture.Navigator.CurrentPage!.ViewModel);
        fixture.Navigator.ForwardStack.Should().HaveCount(3);
        fixture.Stack.Should().HaveCount(1);
    });

    [Test]
    public Task Pop_When_ThePageRefusesToBeLeft_Then_ItShouldComeBack() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        var order = await fixture.OpenOrder(1);
        var view = fixture.View<OrderView>();
        order.IsLocked = true;

        await fixture.HostPage.PopAsync(false);
        await UI.Until(() => fixture.Stack.Count == 2);

        fixture.View<OrderView>().Should().BeSameAs(view);
        fixture.Navigator.CurrentPage!.ViewModel.Should().BeSameAs(order);
        await UI.Until(() => view.IsLoaded);
        view.IsLoaded.Should().BeTrue();
        NavigationFixture.Named<Entry>(view, "Note").Handler.Should().NotBeNull();
    });

    [Test]
    public Task Back_When_ItIsRequested_Then_ThePageBeforeShouldBeShownOnce() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);

        (await fixture.RequestBack()).Should().BeTrue();
        fixture.View<OrdersView>().IsLoaded.Should().BeTrue();

        (await fixture.RequestBack()).Should().BeFalse("on Android the app has to go away then");
        fixture.Navigator.ForwardStack.Should().HaveCount(1);
    });

    [Test]
    public Task Back_When_ItIsRequestedDuringATransition_Then_ItShouldCount() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        for (var orderId = 1; orderId <= 4; orderId++)
        {
            await fixture.OpenOrder(orderId);
        }

        fixture.HostPage.IsAnimated = true;
        for (var i = 0; i < 3; i++)
        {
            ((IWindow)fixture.Window).BackButtonClicked().Should().BeTrue();
        }

        await UI.Until(() => fixture.Stack.Count == 2);
        fixture.HostPage.CurrentPage.Title.Should().Be("Order 1");
        fixture.Navigator.BackStack.Should().HaveCount(1);
        await UI.Until(() => fixture.HostPage.CurrentPage.IsLoaded);
        fixture.View<OrderView>().IsLoaded.Should().BeTrue();
    });

    [Test]
    public Task Back_When_TheAppHasPushedAPage_Then_ItShouldOnlyPopThat() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        await fixture.HostPage.PushAsync(new ContentPage { Title = "About" }, false);

        (await fixture.RequestBack()).Should().BeTrue();

        fixture.HostPage.CurrentPage.Title.Should().Be("Order 1");
        fixture.Navigator.BackStack.Should().HaveCount(1);
    });

    [Test]
    public Task Back_When_AltLeftIsPressed_Then_ThePageBeforeShouldBeShown() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);

        await fixture.PressBack();
        await fixture.PressBack();

        fixture.View<OrdersView>().IsLoaded.Should().BeTrue();
        fixture.Navigator.ForwardStack.Should().HaveCount(1);
    });

    [Test]
    public Task Back_When_PagesHaveNavigatorsOfTheirOwn_Then_TheOneThatIsShownShouldGoBackOnce() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.Navigator.NavigateAsync<WorkspaceViewModel>();
        await UI.Idle();
        var workspace = (WorkspaceViewModel)fixture.Navigator.CurrentPage!.ViewModel;
        await workspace.First.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1));
        await workspace.Second.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(2002));
        await UI.Idle();
        var view = fixture.View<WorkspaceView>();
        NavigationFixture.Descendants(view).OfType<OrderView>().Select(x => ((OrderViewModel)x.BindingContext).Title).Should().BeEquivalentTo("Order 1", "Order 2002");

        await fixture.PressBack();
        workspace.First.CanGoBack.Should().BeFalse();
        workspace.Second.CanGoBack.Should().BeTrue();
        await NavigationFixture.Click(NavigationFixture.Named<Button>(view, "SecondTab"));
        await fixture.RequestBack();
        workspace.Second.CanGoBack.Should().BeFalse();
        fixture.Navigator.CurrentPage.ViewModel.Should().BeSameAs(workspace);
        await fixture.PressBack();

        fixture.View<OrdersView>().IsLoaded.Should().BeTrue();
    });

    [Test]
    public Task Session_When_TheAppGoesToTheBackground_Then_ItShouldBeSaved() => UI.Run(async () =>
    {
        var store = new MemoryStore();
        await using var fixture = await NavigationFixture.Show(store);
        await fixture.Navigator.NavigateAsync<WorkspaceViewModel>();
        await UI.Idle();

        ((IWindow)fixture.Window).Stopped();

        store.Saves.Should().Be(1, "hosts of nested navigators leave it to the outermost");
        store.Session.Should().Contain("workspace");
        await NavigationFixture.Close(fixture.Window);
        store.Saves.Should().Be(2);
        ((IWindow)fixture.Window).Stopped();
        store.Saves.Should().Be(2, "a host that is gone does not save any more");
    });

    [Test]
    [Arguments(0)]
    [Arguments(10)]
    public Task Restore_When_ThereWasAHistory_Then_ItShouldBeOnTheStack(int cacheCapacity) => UI.Run(async () =>
    {
        var store = new MemoryStore();
        await using (var fixture = await NavigationFixture.Show(store, cacheCapacity))
        {
            await fixture.OpenOrder(1);
            (await fixture.OpenOrder(2)).Note = "Heavy";
            await NavigationFixture.Close(fixture.Window);
        }

        await using var restored = await NavigationFixture.Show(store, cacheCapacity);
        restored.Stack.Should().HaveCount(3);
        NavigationFixture.Named<Entry>(restored.HostPage.CurrentPage, "Note").Text.Should().Be("Heavy");
        await restored.HostPage.PopAsync(false);
        await UI.Idle();

        restored.HostPage.CurrentPage.Title.Should().Be("Order 1");
        restored.View<OrderView>().IsLoaded.Should().BeTrue();
    });

    [Test]
    public Task Host_When_AnotherOneTakesTheNavigatorOver_Then_ItShouldShowAViewOfItsOwn() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        var order = await fixture.OpenOrder(1);
        order.Note = "Fragile";
        var view = fixture.View<OrderView>();
        await NavigationFixture.Close(fixture.Window);
        fixture.Navigator.CurrentPage!.Host.Should().BeNull();

        var host = new NavigationHostPage { Navigator = fixture.Navigator };
        await NavigationFixture.Open(fixture.CreateWindow(host));

        var newView = NavigationFixture.Descendants(host).OfType<OrderView>().Single(x => x.IsLoaded);
        newView.Should().NotBeSameAs(view, "a view does not outlive its window on every platform");
        newView.BindingContext.Should().BeSameAs(order);
        NavigationFixture.Named<Entry>(newView, "Note").Text.Should().Be("Fragile");
        fixture.Navigator.CurrentPage.Host.Should().BeSameAs(host);
        host.Navigation.NavigationStack.Should().HaveCount(2);
    });

    [Test]
    public Task Navigator_When_ItIsReplaced_Then_TheHostShouldFollowTheNewOneOnly() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        using var otherSession = NavigationFixture.CreateSession();
        await otherSession.RestoreAsync<WorkspaceViewModel>();

        fixture.HostPage.Navigator = otherSession.Navigator;
        await UI.Idle();
        await fixture.OpenOrder(2);

        fixture.View<WorkspaceView>().IsLoaded.Should().BeTrue();
        fixture.Stack.Should().HaveCount(1);
        fixture.HostPage.Navigator = null;
        await UI.Idle();
        ((ContentPage)fixture.HostPage.CurrentPage).Content.Should().BeNull();
        fixture.Stack.Should().HaveCount(1);
    });

    [Test]
    public Task Host_When_ItLeavesTheWindow_Then_TheCurrentPageShouldBeThereWhenItReturns() => UI.Run(async () =>
    {
        var store = new MemoryStore();
        await using var fixture = await NavigationFixture.Show(store);
        await fixture.OpenOrder(1);

        fixture.Window.Page = new ContentPage();
        await UI.Idle();
        store.Saves.Should().Be(1);
        fixture.Navigator.CurrentPage!.Host.Should().BeNull();
        await fixture.OpenOrder(2);
        fixture.Navigator.CurrentPage!.View.Should().BeNull("a host that is not on the screen shows nothing");
        fixture.Window.Page = fixture.HostPage;
        await UI.Until(() => fixture.HostPage.CurrentPage.IsLoaded);

        fixture.HostPage.CurrentPage.Title.Should().Be("Order 2");
        fixture.Stack.Should().HaveCount(3);
        fixture.View<OrderView>().IsLoaded.Should().BeTrue();
    });

    [Test]
    public Task Session_When_NeitherItNorTheStartPageCanBeShown_Then_NothingShouldStay() => UI.Run(async () =>
    {
        var store = new MemoryStore();
        await using (var fixture = await NavigationFixture.Show(store))
        {
            await fixture.Navigator.NavigateAsync<StubbornViewModel>();
            await NavigationFixture.Close(fixture.Window);
        }

        using var session = NavigationFixture.CreateSession(store);
        var host = new NavigationHostPage { Navigator = session.Navigator };
        var window = new Window(host);
        await NavigationFixture.Open(window);

        await FluentActions.Awaiting(async () => await session.RestoreAsync<HomelessViewModel>()).Should().ThrowAsync<Exception>();
        await UI.Idle();

        session.Navigator.CurrentPage.Should().BeNull();
        ((ContentPage)host.CurrentPage).Content.Should().BeNull();
        host.Navigation.NavigationStack.Should().HaveCount(1);
        await NavigationFixture.Close(window);
    });

    [Test]
    public Task View_When_NoneWasAdded_Then_TheDataTemplateShouldBeUsedAndKept() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        fixture.HostPage.ViewTemplateSelector = new PlainTemplateSelector();

        await fixture.Navigator.NavigateAsync<PlainViewModel>();
        await UI.Idle();
        var view = fixture.View<Label>();
        await fixture.OpenOrder(1);
        await fixture.Navigator.GoBackAsync();
        await UI.Idle();

        view.Text.Should().Be("Templated");
        fixture.View<Label>().Should().BeSameAs(view);
    });

    [Test]
    public Task View_When_ThereIsNone_Then_TheCallerShouldHearAboutIt() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();

        var act = async () => await fixture.Navigator.NavigateAsync<PlainViewModel>();

        (await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage("There is no view for *PlainViewModel*");
        ((ContentPage)fixture.HostPage.CurrentPage).Content.Should().BeNull();
        await fixture.Navigator.GoBackAsync();
        await UI.Idle();
        fixture.View<OrdersView>().IsLoaded.Should().BeTrue();
        fixture.Stack.Should().HaveCount(1);
    });

    [Test]
    [MethodDataSource(nameof(UnusableViews))]
    public Task View_When_ItCannotBeOnTheStack_Then_TheCallerShouldHearWhy(Func<object> createView, string message) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(configure: x => x.AddView<PlainViewModel>(_ => createView()));

        for (var i = 0; i < 2; i++)
        {
            var act = async () => await fixture.Navigator.NavigateAsync<PlainViewModel>();

            (await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage(message);
        }
    });

    [Test]
    public Task Page_When_TheViewSaysSomethingAboutIt_Then_ItShouldHaveIt() => UI.Run(async () =>
    {
        var titleView = new Label();
        titleView.SetBinding(Label.TextProperty, new Binding(nameof(PlainViewModel.Text)));
        var view = new ContentView();
        Microsoft.Maui.Controls.NavigationPage.SetHasNavigationBar(view, false);
        Microsoft.Maui.Controls.NavigationPage.SetTitleView(view, titleView);
        await using var fixture = await NavigationFixture.Show(configure: x => x.AddView<PlainViewModel>(_ => view));

        await fixture.Navigator.NavigateAsync<PlainViewModel>();
        await UI.Idle();
        var page = fixture.HostPage.CurrentPage;
        Microsoft.Maui.Controls.NavigationPage.GetHasNavigationBar(page).Should().BeFalse();
        Microsoft.Maui.Controls.NavigationPage.SetHasNavigationBar(view, true);

        Microsoft.Maui.Controls.NavigationPage.GetHasNavigationBar(page).Should().BeTrue();
        Microsoft.Maui.Controls.NavigationPage.GetTitleView(page).Should().BeSameAs(titleView);
        titleView.Text.Should().Be("Plain");
    });

    [Test]
    [Arguments(0)]
    [Arguments(2)]
    public Task Views_When_TheirPagesAreGone_Then_NothingShouldHoldThem(int cacheCapacity) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(cacheCapacity: cacheCapacity);
        var views = new List<WeakReference>();
        for (var orderId = 1; orderId <= 10; orderId++)
        {
            await Open(orderId);
        }

        for (var i = 0; i < 20 && views.Count(x => x.IsAlive) > cacheCapacity + 2; i++)
        {
            await UI.Idle();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        views.Count(x => x.IsAlive).Should().BeLessThanOrEqualTo(cacheCapacity + 2);

        async Task Open(int orderId)
        {
            await fixture.OpenOrder(orderId);
            views.Add(new WeakReference(fixture.View<OrderView>()));
        }
    });

    public static IEnumerable<Func<(Func<object> CreateView, string Message)>> UnusableViews()
    {
        yield return () => (() => new Window(), "*is a window*");
        yield return () => (() => new Microsoft.Maui.Controls.NavigationPage(), "*cannot be inside a NavigationHostPage*");
        yield return () => (() => "text", "*is not a page or a view of MAUI*");
    }
}
