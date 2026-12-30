// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationHostTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tests.Navigation;

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using TUnit.Core;
using Sundew.Navigation;
using Sundew.Xaml.Avalonia.Development.Tester.Navigation;
using Sundew.Xaml.Development.Navigation;
using Sundew.Xaml.Development.Tests.Navigation;
using Sundew.Xaml.Navigation;

[NotInParallel]
public class NavigationHostTests
{
    [Test]
    public Task Navigator_When_ItHasAPage_Then_ItsViewShouldBeShownWithTheViewModel() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();

        fixture.View<OrdersView>().DataContext.Should().BeSameAs(fixture.Navigator.CurrentPage!.ViewModel);
        fixture.View<OrdersView>().Bounds.Size.Should().Be(new Size(600, 700));
        fixture.Navigator.CurrentPage.Host.Should().BeSameAs(fixture.Host);
    });

    [Test]
    [Arguments(10, true)]
    [Arguments(0, false)]
    public Task GoBack_When_PagesAreCachedOrNot_Then_TheViewShouldBeKeptOrCreatedAgain(int cacheCapacity, bool isKept) => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show(cacheCapacity: cacheCapacity);
        await fixture.OpenOrder(1);
        var view = fixture.View<OrderView>();
        NavigationFixture.Named<TextBox>(view, "Note").Text = "Fragile";
        NavigationFixture.Named<ListBox>(view, "Lines").SelectedIndex = 2;
        await fixture.OpenOrder(2);
        NavigationFixture.Named<TextBox>(fixture.Host, "Note").Text.Should().BeNullOrEmpty();

        await fixture.Navigator.GoBackAsync();
        Dispatcher.UIThread.RunJobs();

        ReferenceEquals(fixture.View<OrderView>(), view).Should().Be(isKept);
        fixture.Views().Should().HaveCount(1);
        NavigationFixture.Named<TextBox>(fixture.Host, "Note").Text.Should().Be("Fragile");
        NavigationFixture.Named<ListBox>(fixture.Host, "Lines").SelectedIndex.Should().Be(2);
    });

    [Test]
    public Task PageTransition_When_NavigatedInEachDirection_Then_ItShouldBeReversedForBack() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        var transition = new RecordingTransition();
        fixture.Host.PageTransition = transition;

        await fixture.OpenOrder(1);
        fixture.Views().Should().HaveCount(2, "the page that is left stays until the transition ends");
        fixture.Host.ClipToBounds.Should().BeTrue("a page that slides must not cover what is beside the host");
        fixture.Views().Select(IsClickable).Should().Equal(new[] { false, true }, "a click belongs to the page that is coming");
        transition.End();
        Dispatcher.UIThread.RunJobs();
        fixture.Views().Should().HaveCount(1);
        await fixture.Navigator.GoBackAsync();
        Dispatcher.UIThread.RunJobs();
        transition.End();
        Dispatcher.UIThread.RunJobs();
        await fixture.Navigator.GoForwardAsync();
        Dispatcher.UIThread.RunJobs();
        transition.End();
        Dispatcher.UIThread.RunJobs();
        await fixture.Navigator.NavigateAsync<OrdersViewModel>(NavigationOptions.ReplaceCurrent);
        Dispatcher.UIThread.RunJobs();
        transition.End();
        Dispatcher.UIThread.RunJobs();

        transition.Directions.Should().Equal(true, false, true, true);
        transition.Sizes.Should().AllBeEquivalentTo(new Size(600, 700), "a slide has to know how far it goes");
        transition.Cancelled.Should().Be(0);
        fixture.Views().Should().HaveCount(1);
    });

    [Test]
    public Task PageTransition_When_TheNextNavigationComesBeforeItEnds_Then_OnlyTheNextPageShouldStay() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        var transition = new RecordingTransition();
        fixture.Host.PageTransition = transition;
        var orders = fixture.View<OrdersView>();

        await fixture.OpenOrder(1);
        await fixture.Navigator.GoBackAsync();
        Dispatcher.UIThread.RunJobs();
        transition.Cancelled.Should().Be(1);
        transition.End();
        Dispatcher.UIThread.RunJobs();

        fixture.Views().Should().Equal(orders);
        orders.IsEffectivelyVisible.Should().BeTrue();
    });

    [Test]
    public Task PageTransition_When_SeveralNavigationsComeAtOnce_Then_ItShouldRunOnce() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        var transition = new RecordingTransition();
        fixture.Host.PageTransition = transition;

        for (var orderId = 1; orderId <= 5; orderId++)
        {
            await fixture.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(orderId));
        }

        Dispatcher.UIThread.RunJobs();
        transition.End();
        Dispatcher.UIThread.RunJobs();

        transition.Directions.Should().Equal(true);
        ((OrderViewModel)fixture.View<OrderView>().DataContext!).Title.Should().Be("Order 5");
    });

    [Test]
    public Task PageTransition_When_TheNavigatorIsReplacedBeforeItStarts_Then_ItShouldNotRun() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        using var otherSession = NavigationFixture.CreateSession();
        await otherSession.RestoreAsync<OrdersViewModel>();
        var transition = new RecordingTransition();
        fixture.Host.PageTransition = transition;

        await fixture.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1));
        fixture.Host.Navigator = otherSession.Navigator;
        Dispatcher.UIThread.RunJobs();

        transition.Directions.Should().BeEmpty();
        fixture.View<OrdersView>().DataContext.Should().BeSameAs(otherSession.Navigator.CurrentPage!.ViewModel);
    });

    [Test]
    public Task PageTransition_When_TheHostIsHidden_Then_ThePageShouldBeReplacedAtOnce() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        var transition = new RecordingTransition();
        fixture.Host.PageTransition = transition;
        fixture.Host.IsVisible = false;

        await fixture.OpenOrder(1);

        fixture.Views().Should().ContainSingle().Which.Should().BeOfType<OrderView>();
        fixture.Host.IsVisible = true;
        Dispatcher.UIThread.RunJobs();
        transition.Directions.Should().BeEmpty();
    });

    [Test]
    public Task PageTransition_When_ItIsTheDefault_Then_ThePageBeforeShouldFadeAway() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        fixture.Host.ClearValue(NavigationHost.PageTransitionProperty);

        await fixture.OpenOrder(1);
        fixture.Views().Should().HaveCount(2);
        for (var i = 0; i < 100 && fixture.Views().Count > 1; i++)
        {
            await Task.Delay(20);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }

        fixture.Views().Should().HaveCount(1);
        fixture.View<OrderView>().IsEffectivelyVisible.Should().BeTrue();
    });

    [Test]
    public Task Host_When_ItLeavesTheScreenDuringATransition_Then_TheCurrentPageShouldBeThereWhenItReturns() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        fixture.Host.PageTransition = new RecordingTransition();
        await fixture.OpenOrder(1);

        fixture.Window.Content = null;
        Dispatcher.UIThread.RunJobs();
        fixture.Navigator.CurrentPage!.Host.Should().BeNull();
        await fixture.OpenOrder(2);
        fixture.Navigator.CurrentPage!.View.Should().BeNull("a host that is not on the screen shows nothing");
        fixture.Window.Content = fixture.Host;
        Dispatcher.UIThread.RunJobs();

        ((OrderViewModel)fixture.View<OrderView>().DataContext!).Title.Should().Be("Order 2");
        fixture.Navigator.CurrentPage.Host.Should().BeSameAs(fixture.Host);
    });

    [Test]
    public Task Host_When_AnotherOneTakesTheNavigatorOver_Then_ItShouldGetTheView() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        var view = fixture.View<OrdersView>();
        fixture.Window.Close();
        Dispatcher.UIThread.RunJobs();

        var host = new NavigationHost { Navigator = fixture.Navigator };
        fixture.CreateWindow(host).Show();
        Dispatcher.UIThread.RunJobs();

        TopLevel.GetTopLevel(view).Should().BeSameAs(TopLevel.GetTopLevel(host));
        fixture.Navigator.CurrentPage!.Host.Should().BeSameAs(host);
    });

    [Test]
    public Task Navigator_When_ItIsReplaced_Then_TheHostShouldFollowTheNewOneOnly() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        using var otherSession = NavigationFixture.CreateSession();
        await otherSession.RestoreAsync<WorkspaceViewModel>();

        fixture.Host.Navigator = otherSession.Navigator;
        Dispatcher.UIThread.RunJobs();
        await fixture.OpenOrder(1);

        fixture.View<WorkspaceView>().IsEffectivelyVisible.Should().BeTrue();
        fixture.Host.Navigator = null;
        Dispatcher.UIThread.RunJobs();
        fixture.Views().Should().BeEmpty();
    });

    [Test]
    public Task Session_When_NeitherItNorTheStartPageCanBeShown_Then_NothingShouldStay() => Headless.Run(async () =>
    {
        var store = new MemoryStore();
        using (var fixture = await NavigationFixture.Show(store))
        {
            await fixture.Navigator.NavigateAsync<StubbornViewModel>();
            fixture.Window.Close();
        }

        using var session = NavigationFixture.CreateSession(store);
        var host = new NavigationHost { Navigator = session.Navigator };
        var window = new Window { Content = host };
        window.Show();

        await FluentActions.Awaiting(async () => await session.RestoreAsync<HomelessViewModel>()).Should().ThrowAsync<Exception>();

        session.Navigator.CurrentPage.Should().BeNull();
        host.GetVisualDescendants().Should().BeEmpty();
        window.Close();
    });

    [Test]
    public Task View_When_NoneWasAdded_Then_TheDataTemplateShouldBeUsedAndKept() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        fixture.Window.DataTemplates.Add(new FuncDataTemplate<PlainViewModel>((x, _) => new TextBlock { Name = "Plain", Text = x.Text }));

        await fixture.Navigator.NavigateAsync<PlainViewModel>();
        Dispatcher.UIThread.RunJobs();
        var view = NavigationFixture.Named<TextBlock>(fixture.Host, "Plain");
        await fixture.OpenOrder(1);
        await fixture.Navigator.GoBackAsync();
        Dispatcher.UIThread.RunJobs();

        view.Text.Should().Be("Plain");
        NavigationFixture.Named<TextBlock>(fixture.Host, "Plain").Should().BeSameAs(view);
    });

    [Test]
    public Task View_When_ThereIsNone_Then_TheCallerShouldHearAboutIt() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();

        var act = async () => await fixture.Navigator.NavigateAsync<PlainViewModel>();

        (await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage("There is no view for *PlainViewModel*");
        fixture.Views().Should().BeEmpty();
        await fixture.Navigator.GoBackAsync();
        Dispatcher.UIThread.RunJobs();
        fixture.View<OrdersView>().IsEffectivelyVisible.Should().BeTrue();
    });

    [Test]
    public Task View_When_ItIsAWindow_Then_TheCallerShouldHearWhy() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show(configure: x => x.AddView<PlainViewModel>(_ => new Window()));

        var act = async () => await fixture.Navigator.NavigateAsync<PlainViewModel>();

        (await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*is a window*");
    });

    [Test]
    public Task Back_When_AltLeftIsPressed_Then_ThePageBeforeShouldBeShown() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);

        fixture.PressBack();
        fixture.PressBack();

        fixture.View<OrdersView>().IsEffectivelyVisible.Should().BeTrue();
        fixture.Navigator.ForwardStack.Should().HaveCount(1);
    });

    [Test]
    public Task Back_When_TheBackButtonOfTheMouseIsPressed_Then_ThePageBeforeShouldBeShown() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);

        fixture.Window.MouseDown(new Point(300, 600), MouseButton.XButton1, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        fixture.View<OrdersView>().IsEffectivelyVisible.Should().BeTrue();
    });

    [Test]
    public Task Back_When_ThereIsNothingToGoBackTo_Then_ThePlatformShouldGetIt() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        var handled = Request(fixture.Window);
        await Task.Yield();
        var handledAtTheStart = Request(fixture.Window);

        handled.Should().BeTrue();
        handledAtTheStart.Should().BeFalse("on Android the app has to close then");

        static bool Request(Window window)
        {
            var e = new global::Avalonia.Interactivity.RoutedEventArgs(TopLevel.BackRequestedEvent);
            window.RaiseEvent(e);
            Dispatcher.UIThread.RunJobs();
            return e.Handled;
        }
    });

    [Test]
    public Task Back_When_PagesHaveNavigatorsOfTheirOwn_Then_TheOneThatIsShownShouldGoBackOnce() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        await fixture.Navigator.NavigateAsync<WorkspaceViewModel>();
        Dispatcher.UIThread.RunJobs();
        var workspace = (WorkspaceViewModel)fixture.Navigator.CurrentPage!.ViewModel;
        await workspace.First.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1));
        await workspace.Second.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(2002));
        Dispatcher.UIThread.RunJobs();

        fixture.PressBack();
        workspace.First.CanGoBack.Should().BeFalse();
        workspace.Second.CanGoBack.Should().BeTrue();
        workspace.SelectedTab = 1;
        Dispatcher.UIThread.RunJobs();
        fixture.PressBack();
        workspace.Second.CanGoBack.Should().BeFalse();
        fixture.Navigator.CurrentPage.ViewModel.Should().BeSameAs(workspace);
        fixture.PressBack();
        fixture.View<OrdersView>().IsEffectivelyVisible.Should().BeTrue();
    });

    [Test]
    public Task Focus_When_ThePageThatHadItIsLeft_Then_ItShouldMoveToTheNextPage() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        NavigationFixture.Named<TextBox>(fixture.Host, "Filter").Focus();
        fixture.Host.PageTransition = new RecordingTransition();

        await fixture.OpenOrder(1);
        fixture.Press(fixture.Window, Key.Tab, PhysicalKey.Tab);

        ((Control)fixture.Window.FocusManager!.GetFocusedElement()!).Name.Should().Be("Note", "it is the first control of the page");
    });

    [Test]
    public Task Focus_When_ItIsElsewhere_Then_ItShouldStayThere() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        fixture.Window.Content = null;
        var button = new Button();
        fixture.Window.Content = new DockPanel { Children = { button, fixture.Host } };
        Dispatcher.UIThread.RunJobs();
        button.Focus();

        await fixture.OpenOrder(1);

        button.IsFocused.Should().BeTrue();
    });

    [Test]
    public Task Session_When_TheWindowIsClosed_Then_ItShouldBeSavedAndRestored() => Headless.Run(async () =>
    {
        var store = new MemoryStore();
        using (var fixture = await NavigationFixture.Show(store))
        {
            await fixture.OpenOrder(7);
            NavigationFixture.Named<TextBox>(fixture.Host, "Note").Text = "Fragile";
            NavigationFixture.Named<ListBox>(fixture.Host, "Lines").SelectedIndex = 1;
            store.Saves.Should().Be(0);
            fixture.Window.Close();
            store.Saves.Should().Be(1, "the process can end right after the window is closed");
        }

        using var restored = await NavigationFixture.Show(store);

        NavigationFixture.Named<TextBlock>(restored.Host, "Title").Text.Should().Be("Order 7");
        NavigationFixture.Named<TextBox>(restored.Host, "Note").Text.Should().Be("Fragile");
        NavigationFixture.Named<ListBox>(restored.Host, "Lines").SelectedIndex.Should().Be(1);
        restored.Navigator.BackStack.Should().HaveCount(1);
    });

    [Test]
    public Task Session_When_TheStoreTakesItsTime_Then_ItShouldBeSavedBeforeTheWindowIsGone() => Headless.Run(async () =>
    {
        var store = new MemoryStore { IsSlow = true };
        using var fixture = await NavigationFixture.Show(store);
        await fixture.OpenOrder(7);

        fixture.Window.Close();

        store.Saves.Should().Be(1);
        SynchronizationContext.Current.Should().NotBeNull();
    });

    [Test]
    public Task Session_When_TheAppGoesToTheBackground_Then_ItShouldBeSaved() => Headless.Run(async () =>
    {
        using var lifetime = PhoneLifetime.Create();
        var store = new MemoryStore();
        using var fixture = await NavigationFixture.Show(store);
        await fixture.Navigator.NavigateAsync<WorkspaceViewModel>();
        Dispatcher.UIThread.RunJobs();

        lifetime.EnterBackground();

        store.Saves.Should().Be(1, "hosts of nested navigators leave it to the outermost");
        store.Session.Should().Contain("workspace");
        fixture.Window.Close();
        lifetime.EnterBackground();
        store.Saves.Should().Be(2, "a host that is gone does not save any more");
    });

    [Test]
    public Task Session_When_ItCannotBeSaved_Then_TheAppShouldStillClose() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show(configure: x => x.WithStore(new BrokenStore()));

        fixture.Window.Close();

        fixture.Window.IsVisible.Should().BeFalse();
    });

    private static bool IsClickable(Control view) => view.GetVisualAncestors().Prepend(view).OfType<Control>().All(x => x.IsHitTestVisible);

    private sealed class BrokenStore : INavigationStore
    {
        public ValueTask<string?> LoadAsync(System.Threading.CancellationToken cancellationToken) => ValueTask.FromResult<string?>(null);

        public ValueTask SaveAsync(string session, System.Threading.CancellationToken cancellationToken) => throw new System.IO.IOException("Full");
    }
}
