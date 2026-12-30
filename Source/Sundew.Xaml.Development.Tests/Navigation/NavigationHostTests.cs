// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationHostTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tests.Navigation;

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using AwesomeAssertions;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;
using Sundew.Xaml.Development.Tests.Navigation;
using Sundew.Xaml.Navigation;
using TUnit.Core;

[NotInParallel]
public class NavigationHostTests
{
    [Test]
    public Task Navigator_When_ItHasAPage_Then_ItsViewShouldBeShownWithTheViewModel() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();

        fixture.View<OrdersView>().DataContext.Should().BeSameAs(fixture.Navigator.CurrentPage!.ViewModel);
        fixture.View<OrdersView>().RenderSize.Should().Be(new Size(600, 700));
        fixture.Navigator.CurrentPage.Host.Should().BeSameAs(fixture.Host);
    });

    [Test]
    [Arguments(10, true)]
    [Arguments(0, false)]
    public Task GoBack_When_PagesAreCachedOrNot_Then_TheViewShouldBeKeptOrCreatedAgain(int cacheCapacity, bool isKept) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(cacheCapacity: cacheCapacity);
        await fixture.OpenOrder(1);
        var view = fixture.View<OrderView>();
        NavigationFixture.Named<TextBox>(view, "Note").Text = "Fragile";
        NavigationFixture.Named<ListBox>(view, "Lines").SelectedIndex = 2;
        await fixture.OpenOrder(2);
        NavigationFixture.Named<TextBox>(fixture.Host, "Note").Text.Should().BeNullOrEmpty();

        await fixture.Navigator.GoBackAsync();
        await UI.Idle();

        ReferenceEquals(fixture.View<OrderView>(), view).Should().Be(isKept);
        fixture.Views().Should().HaveCount(1);
        NavigationFixture.Named<TextBox>(fixture.Host, "Note").Text.Should().Be("Fragile");
        NavigationFixture.Named<ListBox>(fixture.Host, "Lines").SelectedIndex.Should().Be(2);
        ((ListBoxItem)NavigationFixture.Named<ListBox>(fixture.Host, "Lines").ItemContainerGenerator.ContainerFromIndex(2)).IsSelected.Should().BeTrue();
    });

    [Test]
    public Task PageTransition_When_NavigatedInEachDirection_Then_ItShouldBeReversedForBack() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        var transition = new RecordingTransition();
        fixture.Host.PageTransition = transition;

        await fixture.OpenOrder(1);
        fixture.Views().Should().HaveCount(2, "the page that is left stays until the transition ends");
        LayoutInformation.GetLayoutClip(fixture.Host).Bounds.Width.Should().Be(fixture.Host.ActualWidth, "a page that slides must not cover what is beside the host");
        fixture.Views().Select(IsClickable).Should().Equal(new[] { false, true }, "a click belongs to the page that is coming");
        await transition.End();
        fixture.Views().Should().HaveCount(1);
        await fixture.Navigator.GoBackAsync();
        await UI.Idle();
        await transition.End();
        await fixture.Navigator.GoForwardAsync();
        await UI.Idle();
        await transition.End();
        await fixture.Navigator.NavigateAsync<OrdersViewModel>(NavigationOptions.ReplaceCurrent);
        await UI.Idle();
        await transition.End();

        transition.Directions.Should().Equal(true, false, true, true);
        transition.Sizes.Should().AllBeEquivalentTo(new Size(fixture.Host.ActualWidth, fixture.Host.ActualHeight), "a slide has to know how far it goes");
        transition.Cancelled.Should().Be(0);
        fixture.Views().Should().HaveCount(1);
    });

    [Test]
    public Task PageTransition_When_TheNextNavigationComesBeforeItEnds_Then_OnlyTheNextPageShouldStay() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        var transition = new RecordingTransition();
        fixture.Host.PageTransition = transition;
        var orders = fixture.View<OrdersView>();

        await fixture.OpenOrder(1);
        await fixture.Navigator.GoBackAsync();
        await UI.Idle();
        transition.Cancelled.Should().Be(1);
        await transition.End();

        fixture.Views().Should().ContainSingle().Which.Should().BeSameAs(orders);
        orders.IsLoaded.Should().BeTrue();
    });

    [Test]
    public Task PageTransition_When_SeveralNavigationsComeAtOnce_Then_ItShouldRunOnce() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        var transition = new RecordingTransition();
        fixture.Host.PageTransition = transition;

        for (var orderId = 1; orderId <= 5; orderId++)
        {
            await fixture.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(orderId));
        }

        await UI.Idle();
        await transition.End();

        transition.Directions.Should().Equal(true);
        ((OrderViewModel)fixture.View<OrderView>().DataContext!).Title.Should().Be("Order 5");
    });

    [Test]
    public Task PageTransition_When_TheNavigatorIsReplacedBeforeItStarts_Then_ItShouldNotRun() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        using var otherSession = NavigationFixture.CreateSession();
        await otherSession.RestoreAsync<OrdersViewModel>();
        var transition = new RecordingTransition();
        fixture.Host.PageTransition = transition;

        await fixture.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1));
        fixture.Host.Navigator = otherSession.Navigator;
        await UI.Idle();

        transition.Directions.Should().BeEmpty();
        fixture.View<OrdersView>().DataContext.Should().BeSameAs(otherSession.Navigator.CurrentPage!.ViewModel);
    });

    [Test]
    public Task PageTransition_When_TheHostIsHidden_Then_ThePageShouldBeReplacedAtOnce() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        var transition = new RecordingTransition();
        fixture.Host.PageTransition = transition;
        fixture.Host.Visibility = Visibility.Collapsed;

        await fixture.OpenOrder(1);

        fixture.Views().Should().ContainSingle().Which.Should().BeOfType<OrderView>();
        fixture.Host.Visibility = Visibility.Visible;
        await UI.Idle();
        transition.Directions.Should().BeEmpty();
    });

    [Test]
    public Task PageTransition_When_ItIsTheDefault_Then_ThePageBeforeShouldFadeAway() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        fixture.Host.ClearValue(NavigationHost.PageTransitionProperty);

        // Right away, since the fade can be over by the time everything else is done.
        await fixture.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1));
        fixture.Views().Should().HaveCount(2);
        await UI.Until(() => fixture.Views().Count == 1);

        fixture.Views().Should().HaveCount(1);
        fixture.View<OrderView>().IsLoaded.Should().BeTrue();
    });

    [Test]
    public Task Host_When_ItLeavesTheScreenDuringATransition_Then_TheCurrentPageShouldBeThereWhenItReturns() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        fixture.Host.PageTransition = new RecordingTransition();
        await fixture.OpenOrder(1);

        fixture.Window.Content = null;
        await UI.Idle();
        fixture.Navigator.CurrentPage!.Host.Should().BeNull();
        await fixture.OpenOrder(2);
        fixture.Navigator.CurrentPage!.View.Should().BeNull("a host that is not on the screen shows nothing");
        fixture.Window.Content = fixture.Host;
        await UI.Idle();

        ((OrderViewModel)fixture.View<OrderView>().DataContext!).Title.Should().Be("Order 2");
        fixture.Navigator.CurrentPage.Host.Should().BeSameAs(fixture.Host);
    });

    [Test]
    public Task Host_When_AnotherOneTakesTheNavigatorOver_Then_ItShouldGetTheView() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        var view = fixture.View<OrdersView>();
        await NavigationFixture.Close(fixture.Window);

        var host = new NavigationHost { Navigator = fixture.Navigator };
        await NavigationFixture.Open(fixture.CreateWindow(host));

        NavigationFixture.Descendants(host).Should().Contain(view);
        fixture.Navigator.CurrentPage!.Host.Should().BeSameAs(host);
    });

    [Test]
    public Task Navigator_When_ItIsReplaced_Then_TheHostShouldFollowTheNewOneOnly() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        using var otherSession = NavigationFixture.CreateSession();
        await otherSession.RestoreAsync<WorkspaceViewModel>();

        fixture.Host.Navigator = otherSession.Navigator;
        await UI.Idle();
        await fixture.OpenOrder(1);

        fixture.View<WorkspaceView>().IsLoaded.Should().BeTrue();
        fixture.Host.Navigator = null;
        await UI.Idle();
        fixture.Views().Should().BeEmpty();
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
        var host = new NavigationHost { Navigator = session.Navigator };
        var window = new Window { Content = host, Left = -20000, ShowInTaskbar = false, ShowActivated = false };
        await NavigationFixture.Open(window);

        await FluentActions.Awaiting(async () => await session.RestoreAsync<HomelessViewModel>()).Should().ThrowAsync<Exception>();

        session.Navigator.CurrentPage.Should().BeNull();
        NavigationFixture.Descendants(host).Should().BeEmpty();
        window.Close();
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task View_When_NoneWasAdded_Then_TheDataTemplateOfItsTypeShouldBeUsedAndKept(bool isInHost) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        (isInHost ? fixture.Host.Resources : fixture.Window.Resources).Add(new DataTemplateKey(typeof(PlainViewModel)), CreateTemplate());

        await fixture.Navigator.NavigateAsync<PlainViewModel>();
        await UI.Idle();
        var view = fixture.View<TextBlock>();
        await fixture.OpenOrder(1);
        await fixture.Navigator.GoBackAsync();
        await UI.Idle();

        view.Text.Should().Be("Templated");
        view.DataContext.Should().BeOfType<PlainViewModel>();
        fixture.View<TextBlock>().Should().BeSameAs(view);
    });

    [Test]
    public Task View_When_ThereIsNone_Then_TheCallerShouldHearAboutIt() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();

        var act = async () => await fixture.Navigator.NavigateAsync<PlainViewModel>();

        (await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage("There is no view for *PlainViewModel*");
        fixture.Views().Should().BeEmpty();
        await fixture.Navigator.GoBackAsync();
        await UI.Idle();
        fixture.View<OrdersView>().IsLoaded.Should().BeTrue();
    });

    [Test]
    [Arguments(true, "*is a window*")]
    [Arguments(false, "*only a *Frame can show*")]
    public Task View_When_ItIsAWindowOrAPage_Then_TheCallerShouldHearWhy(bool isWindow, string message) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(configure: x => x.AddView<PlainViewModel>(_ => isWindow ? new Window() : new Page()));

        var act = async () => await fixture.Navigator.NavigateAsync<PlainViewModel>();

        (await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage(message);
    });

    [Test]
    public Task Back_When_AltLeftIsPressed_Then_ThePageBeforeShouldBeShown() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);

        await Input.Press(Key.Left, true);
        await Input.Press(Key.Left, true);

        fixture.View<OrdersView>().IsLoaded.Should().BeTrue();
        fixture.Navigator.ForwardStack.Should().HaveCount(1);
    });

    [Test]
    public Task Back_When_TheBackButtonOfTheMouseIsPressed_Then_ThePageBeforeShouldBeShown() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        await fixture.OpenOrder(2);

        await Input.PressMouseBack(fixture.Window);

        ((OrderViewModel)fixture.View<OrderView>().DataContext).Title.Should().Be("Order 1", "one press is one page");
    });

    [Test]
    public Task Back_When_BackspaceIsPressed_Then_ThePageShouldStay() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);

        await Input.Press(Key.Back);

        fixture.View<OrderView>().IsLoaded.Should().BeTrue("the command has that key, but it belongs to text");
    });

    [Test]
    public Task Back_When_AButtonOutsideTheHostHasTheCommand_Then_ItShouldGoBackAsLongAsItCan() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        fixture.Window.Content = null;
        var button = new Button { Name = "BackButton", Content = "Back", Command = NavigationCommands.BrowseBack };
        fixture.Window.Content = new StackPanel { Children = { button, fixture.Host } };
        await UI.Idle();
        button.IsEnabled.Should().BeFalse();

        await fixture.OpenOrder(1);
        await NavigationFixture.Click(button);

        fixture.View<OrdersView>().IsLoaded.Should().BeTrue();
        button.IsEnabled.Should().BeFalse();
    });

    [Test]
    public Task Back_When_TheHostIsGone_Then_ItsWindowShouldNotGoBackAnyMore() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        fixture.Window.Content = new TextBox();
        Input.Activate(fixture.Window);
        await UI.Idle();

        await Input.Press(Key.Left, true);

        fixture.Session.CanGoBack.Should().BeTrue();
        NavigationCommands.BrowseBack.CanExecute(null, fixture.Window).Should().BeFalse();
    });

    [Test]
    public Task Session_When_TheUserSignsOut_Then_ItShouldBeSaved() => UI.Run(async () =>
    {
        var store = new MemoryStore();
        await using var fixture = await NavigationFixture.Show(store);
        await fixture.Navigator.NavigateAsync<WorkspaceViewModel>();
        await UI.Idle();

        SignOut();

        store.Saves.Should().Be(1, "hosts of nested navigators leave it to the outermost");
        store.Session.Should().Contain("workspace");
        await NavigationFixture.Close(fixture.Window);
        SignOut();
        store.Saves.Should().Be(2, "a host that is gone does not save any more");

        static void SignOut()
        {
            var arguments = (SessionEndingCancelEventArgs)Activator.CreateInstance(typeof(SessionEndingCancelEventArgs), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, [ReasonSessionEnding.Logoff], null)!;
            typeof(Application).GetMethod("OnSessionEnding", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(Application.Current, [arguments]);
        }
    });

    [Test]
    public Task Focus_When_ThePageIsLeftWhileAnotherWindowIsActive_Then_ItShouldNotBeTakenUntilTheWindowIsActiveAgain() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        NavigationFixture.Named<TextBox>(fixture.Host, "Filter").Focus();
        var other = new TextBox { Name = "Other" };
        await NavigationFixture.Open(fixture.CreateWindow(other));
        other.Focus();

        await fixture.OpenOrder(1);
        NavigationFixture.FocusedName().Should().Be("Other");
        Input.Activate(fixture.Window);
        await UI.Idle();
        await Input.Press(Key.Tab);

        NavigationFixture.FocusedName().Should().Be("Note", "it is the first control of the page");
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

        await Input.Press(Key.Left, true);
        workspace.First.CanGoBack.Should().BeFalse();
        workspace.Second.CanGoBack.Should().BeTrue();
        workspace.SelectedTab = 1;
        await UI.Idle();
        await Input.Press(Key.Left, true);
        workspace.Second.CanGoBack.Should().BeFalse();
        fixture.Navigator.CurrentPage.ViewModel.Should().BeSameAs(workspace);
        await Input.Press(Key.Left, true);
        fixture.View<OrdersView>().IsLoaded.Should().BeTrue();
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Focus_When_ThePageThatHadItIsLeft_Then_ItShouldMoveToTheNextPage(bool hasTransition) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        fixture.Window.Content = null;
        await UI.Idle();
        fixture.Window.Content = new StackPanel { Children = { new Button { Name = "Before", Content = "Before" }, fixture.Host } };
        await UI.Until(() => fixture.Host.IsLoaded);
        NavigationFixture.Named<TextBox>(fixture.Host, "Filter").Focus();
        fixture.Host.PageTransition = hasTransition ? new RecordingTransition() : null;

        await fixture.OpenOrder(1);
        await Input.Press(Key.Tab);

        NavigationFixture.FocusedName().Should().Be("Note", "it is the first control of the page");
    });

    [Test]
    public Task Focus_When_ItIsElsewhere_Then_ItShouldStayThere() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        fixture.Window.Content = null;
        var button = new Button { Name = "Elsewhere", Content = "Elsewhere" };
        fixture.Window.Content = new StackPanel { Children = { button, fixture.Host } };
        await UI.Idle();
        button.Focus();

        await fixture.OpenOrder(1);

        NavigationFixture.FocusedName().Should().Be("Elsewhere");
    });

    [Test]
    public Task Session_When_TheWindowIsClosed_Then_ItShouldBeSavedAndRestored() => UI.Run(async () =>
    {
        var store = new MemoryStore();
        await using (var fixture = await NavigationFixture.Show(store))
        {
            await fixture.OpenOrder(7);
            NavigationFixture.Named<TextBox>(fixture.Host, "Note").Text = "Fragile";
            NavigationFixture.Named<ListBox>(fixture.Host, "Lines").SelectedIndex = 1;
            store.Saves.Should().Be(0);
            fixture.Window.Close();
            store.Saves.Should().Be(1, "the process can end right after the window is closed");
        }

        await using var restored = await NavigationFixture.Show(store);

        NavigationFixture.Named<TextBlock>(restored.Host, "Title").Text.Should().Be("Order 7");
        NavigationFixture.Named<TextBox>(restored.Host, "Note").Text.Should().Be("Fragile");
        NavigationFixture.Named<ListBox>(restored.Host, "Lines").SelectedIndex.Should().Be(1);
        restored.Navigator.BackStack.Should().HaveCount(1);
    });

    [Test]
    public Task Session_When_TheStoreTakesItsTime_Then_ItShouldBeSavedBeforeTheWindowIsGone() => UI.Run(async () =>
    {
        var store = new MemoryStore { IsSlow = true };
        await using var fixture = await NavigationFixture.Show(store);
        await fixture.OpenOrder(7);

        fixture.Window.Close();

        store.Saves.Should().Be(1);
        SynchronizationContext.Current.Should().NotBeNull();
    });

    [Test]
    public Task Session_When_ItCannotBeSaved_Then_TheAppShouldStillClose() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(configure: x => x.WithStore(new BrokenStore()));

        await NavigationFixture.Close(fixture.Window);

        fixture.Host.IsLoaded.Should().BeFalse();
    });

    private static DataTemplate CreateTemplate()
    {
        var text = new FrameworkElementFactory(typeof(TextBlock));
        text.SetValue(TextBlock.TextProperty, "Templated");
        return new DataTemplate(typeof(PlainViewModel)) { VisualTree = text };
    }

    private static bool IsClickable(FrameworkElement view) => ((UIElement)view.Parent).IsHitTestVisible;

    private sealed class BrokenStore : INavigationStore
    {
        public ValueTask<string?> LoadAsync(System.Threading.CancellationToken cancellationToken) => ValueTask.FromResult<string?>(null);

        public ValueTask SaveAsync(string session, System.Threading.CancellationToken cancellationToken) => throw new System.IO.IOException("Full");
    }
}
