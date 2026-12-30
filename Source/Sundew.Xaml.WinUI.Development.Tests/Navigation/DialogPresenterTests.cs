// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogPresenterTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.WinUI.Development.Tests.Navigation;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.System;
using TUnit.Core;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;
using Sundew.Xaml.Development.Tests.Navigation;
using Sundew.Xaml.Navigation;

/// <summary>
/// The same dialog in a window and in an overlay.
/// </summary>
[NotInParallel]
public class DialogPresenterTests
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task ShowDialog_When_ItIsAnswered_Then_TheOpenerShouldGetTheResult(bool useOverlay) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        var order = await fixture.OpenOrder(1);

        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        var root = fixture.Dialogs().Single();
        NavigationFixture.Named<TextBlock>(root, "Question").Text.Should().Be("Delete order 1?");
        await NavigationFixture.Click(NavigationFixture.Named<Button>(root, "Yes"));

        order.Answer.Should().Be("Yes");
        fixture.Dialogs().Should().BeEmpty();
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Back_When_TheDialogHasAHistory_Then_ItShouldGoBackFirstAndThenClose(bool useOverlay) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        var order = await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        var root = fixture.Dialogs().Single();
        await NavigationFixture.Click(NavigationFixture.Named<Button>(root, "More"));
        NavigationFixture.Descendants(root).OfType<ConfirmDetailsView>().Should().NotBeEmpty();

        await fixture.PressBack();
        fixture.Session.CanGoBack.Should().BeTrue();
        fixture.Dialogs().Should().HaveCount(1);
        await fixture.PressBack();

        fixture.Dialogs().Should().BeEmpty();
        order.Answer.Should().Be("Closed without an answer");
        ((OrderViewModel)fixture.Navigator.CurrentPage!.ViewModel).Should().BeSameAs(order, "only the dialog is left");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Escape_When_ItIsPressed_Then_TheDialogShouldClose(bool useOverlay) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        var order = await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        var root = fixture.Dialogs().Single();

        await Input.Press(fixture.Window, VirtualKey.Escape);

        order.Answer.Should().Be("Closed without an answer");
        fixture.Dialogs().Should().BeEmpty();
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Close_When_APageOfTheDialogRefuses_Then_TheDialogShouldStay(bool useOverlay) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        await fixture.OpenOrder(1);
        var result = fixture.Navigator.ShowDialogAsync<LockedViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Sure?")).AsTask();
        await UI.Idle();
        var locked = (LockedViewModel)fixture.Navigator.CurrentPage!.Dialogs.Single().Navigator.CurrentPage!.ViewModel;
        var root = fixture.Dialogs().Single();

        await Close(root);
        result.IsCompleted.Should().BeFalse();
        fixture.Dialogs().Should().HaveCount(1);
        locked.IsLocked = false;
        await Close(root);

        (await result).Should().BeOfType<NavigationResult<Confirmation>.Cancelled>();
        fixture.Dialogs().Should().BeEmpty();

        async Task Close(FrameworkElement dialog)
        {
#if SUNDEW_WINUI
            if (!useOverlay)
            {
                Input.PressCloseButton(((RecordingDialogPresenter)fixture.Presenter).Windows.Single());
                await UI.Idle();
                return;
            }
#endif
            await Input.Press(fixture.Window, VirtualKey.Escape);
        }
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Page_When_ItIsLeftUnderADialog_Then_TheDialogShouldGo(bool useOverlay) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));

        await fixture.OpenOrder(2);

        fixture.Dialogs().Should().BeEmpty();
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Restore_When_ADialogWasOpen_Then_ItShouldOpenWithTheWindow(bool useOverlay) => UI.Run(async () =>
    {
        var store = new MemoryStore();
        await using (var fixture = await NavigationFixture.Show(store, presenter: Create(useOverlay)))
        {
            await fixture.OpenOrder(1);
            await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
            var root = fixture.Dialogs().Single();
            NavigationFixture.Named<TextBox>(root, "Reason").Text = "Out of stock";
            await NavigationFixture.Click(NavigationFixture.Named<Button>(root, "More"));
            await NavigationFixture.Close(fixture.Window);
            fixture.Dialogs().Should().BeEmpty();
        }

        // Restored before its window is opened, as an app does that starts.
        await using var restored = await NavigationFixture.Show(store, presenter: Create(useOverlay));
        var restoredRoot = restored.Dialogs().Single();
        NavigationFixture.Descendants(restoredRoot).OfType<ConfirmDetailsView>().Should().NotBeEmpty();
        await restored.PressBack();
        NavigationFixture.Named<TextBox>(restoredRoot, "Reason").Text.Should().Be("Out of stock");
        await NavigationFixture.Click(NavigationFixture.Named<Button>(restoredRoot, "Yes"));

        ((OrderViewModel)restored.Navigator.CurrentPage!.ViewModel).Answer.Should().Be("Yes, after a restart");
        restored.Dialogs().Should().BeEmpty();
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Dialog_When_ItsPageMovesToAnotherWindow_Then_ItShouldFollow(bool useOverlay) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        var order = await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        await NavigationFixture.Close(fixture.Window);

        var window = fixture.CreateWindow(new NavigationHost { Navigator = fixture.Navigator });
        await NavigationFixture.Open(window);
        await UI.Until(() => fixture.Dialogs(window).Count > 0);
        var root = fixture.Dialogs(window).Single();
        await NavigationFixture.Click(NavigationFixture.Named<Button>(root, "No"));

        order.Answer.Should().Be("No");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Dialog_When_ItsFirstPageAnswersAtOnce_Then_NothingShouldBeShown(bool useOverlay) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        await fixture.OpenOrder(1);

        var result = await fixture.Navigator.ShowDialogAsync<HastyViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Sure?"));

        result.Should().BeOfType<NavigationResult<Confirmation>.Completed>();
        fixture.Dialogs().Should().BeEmpty();
    });

    [Test]
    public Task Overlay_When_ItIsOpen_Then_OnlyTheDialogShouldBeUsable() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: new OverlayDialogPresenter());
        await fixture.OpenOrder(1);
        var delete = NavigationFixture.Named<Button>(fixture.Host, "Delete");
        delete.Focus(FocusState.Keyboard);
        await NavigationFixture.Click(delete);
        var overlay = fixture.Dialogs().Single();
        overlay.ActualSize.Should().Be(fixture.Host.ActualSize);

        var focused = new List<string?>();
        for (var i = 0; i < 6; i++)
        {
            await Input.Press(fixture.Window, VirtualKey.Tab);
            focused.Add(NavigationFixture.FocusedName(overlay));
        }

        focused.Should().Equal("Reason", "Yes", "No", "More", "Reason", "Yes");
        await Input.Press(fixture.Window, VirtualKey.Escape);
        NavigationFixture.FocusedName(fixture.Host).Should().Be("Delete", "the keyboard goes on where it was");
    });

    [Test]
    public Task Overlay_When_ADialogOpensAnother_Then_TheNewerShouldBeOnTop() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: new OverlayDialogPresenter());
        await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        var dialogNavigator = fixture.Navigator.CurrentPage!.Dialogs.Single().Navigator;
        var inner = dialogNavigator.ShowDialogAsync<ConfirmViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Really?")).AsTask();
        await UI.Idle();

        fixture.Dialogs().Should().HaveCount(2);
        await Input.Press(fixture.Window, VirtualKey.Escape);

        (await inner).Should().BeOfType<NavigationResult<Confirmation>.Cancelled>();
        NavigationFixture.Named<TextBlock>(fixture.Dialogs().Single(), "Question").Text.Should().Be("Delete order 1?");
    });

#if SUNDEW_WINUI
    [Test]
    public Task Window_When_ItOpens_Then_ItShouldFitTheDialogAndBelongToTheOwner() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));

        var window = ((RecordingDialogPresenter)fixture.Presenter).Windows.Single();
        var appWindow = window.AppWindow;
        var owner = fixture.Window.AppWindow;
        var scale = window.Content.XamlRoot.RasterizationScale;

        window.Title.Should().Be("Owner");
        Input.IsEnabled(fixture.Window).Should().BeFalse("only the dialog can be used");
        Input.OwnerOf(window).Should().Be(WinRT.Interop.WindowNative.GetWindowHandle(fixture.Window));
        var view = NavigationFixture.Descendants(window.Content).OfType<ConfirmView>().Single();
        view.ActualWidth.Should().BeInRange(200, 500);
        view.ActualHeight.Should().BeInRange(100, 400);
        appWindow.ClientSize.Width.Should().Be((int)Math.Ceiling(view.ActualWidth * scale));
        appWindow.ClientSize.Height.Should().Be((int)Math.Ceiling(view.ActualHeight * scale));
        (appWindow.Position.X + (appWindow.Size.Width / 2)).Should().BeCloseTo(owner.Position.X + (owner.Size.Width / 2), 2);
        (appWindow.Position.Y + (appWindow.Size.Height / 2)).Should().BeCloseTo(owner.Position.Y + (owner.Size.Height / 2), 2);

        await NavigationFixture.Click(NavigationFixture.Named<Button>(window.Content, "Yes"));
        Input.IsEnabled(fixture.Window).Should().BeTrue();
    });

    [Test]
    public Task Window_When_ItsOwnerIsClosed_Then_ItShouldCloseToo() => UI.Run(async () =>
    {
        var store = new MemoryStore();
        await using var fixture = await NavigationFixture.Show(store, presenter: Create(false));
        await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        var presenter = (RecordingDialogPresenter)fixture.Presenter;
        presenter.Windows.Should().HaveCount(1);

        await NavigationFixture.Close(fixture.Window);

        presenter.Windows.Should().BeEmpty("the app never ends while the framework thinks that a window is open");
        store.Saves.Should().Be(1);
        fixture.Navigator.CurrentPage!.Dialogs.Should().HaveCount(1, "it is there again after a restart");
    });
#endif

    private static DialogPresenter Create(bool useOverlay)
    {
        return useOverlay ? new OverlayDialogPresenter() : new RecordingDialogPresenter();
    }
}
