// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogPresenterTests.cs" company="Sundews">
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
/// Dialogs above the page.
/// </summary>
[NotInParallel]
public class DialogPresenterTests
{
    [Test]
    public Task ShowDialog_When_ItIsAnswered_Then_TheOpenerShouldGetTheResult() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        var order = await fixture.OpenOrder(1);

        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.HostPage.CurrentPage, "Delete"));
        var dialog = fixture.Dialogs().Single();
        NavigationFixture.Named<Label>(dialog, "Question").Text.Should().Be("Delete order 1?");
        dialog.Width.Should().Be(fixture.HostPage.Width);
        var view = NavigationFixture.Descendants(dialog).OfType<ConfirmView>().Single();
        view.Width.Should().BeInRange(200, 500);
        view.Height.Should().BeInRange(100, 400);
        fixture.View<OrderView>().IsLoaded.Should().BeTrue("one sees it through the dialog");
        await NavigationFixture.Click(NavigationFixture.Named<Button>(dialog, "Yes"));

        order.Answer.Should().Be("Yes");
        fixture.Dialogs().Should().BeEmpty();
        fixture.Window.Navigation.ModalStack.Should().BeEmpty();
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Back_When_TheDialogHasAHistory_Then_ItShouldGoBackFirstAndThenClose(bool isKey) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        var order = await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.HostPage.CurrentPage, "Delete"));
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Dialogs().Single(), "More"));
        NavigationFixture.Descendants(fixture.Dialogs().Single()).OfType<ConfirmDetailsView>().Should().NotBeEmpty();

        await Back();
        fixture.Dialogs().Should().HaveCount(1);
        await Back();

        fixture.Dialogs().Should().BeEmpty();
        order.Answer.Should().Be("Closed without an answer");
        ((OrderViewModel)fixture.Navigator.CurrentPage!.ViewModel).Should().BeSameAs(order, "only the dialog is left");

        async Task Back()
        {
            if (isKey)
            {
                await fixture.PressBack();
            }
            else
            {
                (await fixture.RequestBack()).Should().BeTrue();
            }
        }
    });

    [Test]
    public Task Escape_When_APageOfTheDialogRefuses_Then_TheDialogShouldStay() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        var result = fixture.Navigator.ShowDialogAsync<LockedViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Sure?")).AsTask();
        await UI.Until(() => fixture.Dialogs().Count == 1);
        var locked = (LockedViewModel)fixture.Navigator.CurrentPage!.Dialogs.Single().Navigator.CurrentPage!.ViewModel;

        await fixture.Press(VirtualKey.Escape);
        result.IsCompleted.Should().BeFalse();
        (await fixture.RequestBack()).Should().BeTrue("the page below must not get it");
        fixture.Dialogs().Should().HaveCount(1);
        locked.IsLocked = false;
        await fixture.Press(VirtualKey.Escape);

        (await result).Should().BeOfType<NavigationResult<Confirmation>.Cancelled>();
        fixture.Dialogs().Should().BeEmpty();
    });

    [Test]
    public Task Keyboard_When_ADialogIsOpen_Then_OnlyTheDialogShouldGetIt() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        var delete = NavigationFixture.Named<Button>(fixture.HostPage.CurrentPage, "Delete");
        delete.Focus();
        await NavigationFixture.Click(delete);
        var dialog = fixture.Dialogs().Single();

        var focused = new List<string?>();
        for (var i = 0; i < 6; i++)
        {
            await fixture.Press(VirtualKey.Tab);
            focused.Add(NavigationFixture.Descendants(dialog).OfType<VisualElement>().SingleOrDefault(x => x.IsFocused && x is Button or Entry)?.StyleId);
        }

        focused.Should().Equal("Reason", "Yes", "No", "More", "Reason", "Yes");
        await fixture.Press(VirtualKey.Escape);
        fixture.Dialogs().Should().BeEmpty();
        delete.IsFocused.Should().BeTrue("the keyboard goes on where it was");
    });

    [Test]
    public Task Page_When_ItIsLeftUnderADialog_Then_TheDialogShouldGo() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.HostPage.CurrentPage, "Delete"));

        await fixture.OpenOrder(2);

        fixture.Dialogs().Should().BeEmpty();
        fixture.HostPage.CurrentPage.Title.Should().Be("Order 2");
    });

    [Test]
    [Arguments(0)]
    [Arguments(10)]
    public Task Restore_When_ADialogWasOpen_Then_ItShouldOpenWithTheWindow(int cacheCapacity) => UI.Run(async () =>
    {
        var store = new MemoryStore();
        await using (var fixture = await NavigationFixture.Show(store, cacheCapacity))
        {
            await fixture.OpenOrder(1);
            await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.HostPage.CurrentPage, "Delete"));
            NavigationFixture.Named<Entry>(fixture.Dialogs().Single(), "Reason").Text = "Out of stock";
            await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Dialogs().Single(), "More"));
            await NavigationFixture.Close(fixture.Window);
        }

        // Restored before its window is opened, as an app does that starts.
        await using var restored = await NavigationFixture.Show(store, cacheCapacity);
        await UI.Until(() => restored.Dialogs().Count == 1);
        NavigationFixture.Descendants(restored.Dialogs().Single()).OfType<ConfirmDetailsView>().Single().IsLoaded.Should().BeTrue();
        await restored.PressBack();
        NavigationFixture.Named<Entry>(restored.Dialogs().Single(), "Reason").Text.Should().Be("Out of stock");
        await NavigationFixture.Click(NavigationFixture.Named<Button>(restored.Dialogs().Single(), "Yes"));

        ((OrderViewModel)restored.Navigator.CurrentPage!.ViewModel).Answer.Should().Be("Yes, after a restart");
        restored.Dialogs().Should().BeEmpty();
    });

    [Test]
    public Task Dialog_When_ItsPageMovesToAnotherWindow_Then_ItShouldFollow() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        var order = await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.HostPage.CurrentPage, "Delete"));
        await NavigationFixture.Close(fixture.Window);

        var window = fixture.CreateWindow(new NavigationHostPage { Navigator = fixture.Navigator });
        await NavigationFixture.Open(window);
        await UI.Until(() => fixture.Dialogs(window).Count == 1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Dialogs(window).Single(), "No"));

        order.Answer.Should().Be("No");
    });

    [Test]
    public Task Dialog_When_ItsFirstPageAnswersAtOnce_Then_NothingShouldBeShown() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);

        var result = await fixture.Navigator.ShowDialogAsync<HastyViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Sure?"));
        await UI.Idle();

        result.Should().BeOfType<NavigationResult<Confirmation>.Completed>();
        fixture.Window.Navigation.ModalStack.Should().BeEmpty();
    });

    [Test]
    public Task Dialog_When_ItOpensAnother_Then_TheNewerShouldBeOnTop() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.HostPage.CurrentPage, "Delete"));
        var inner = fixture.Navigator.CurrentPage!.Dialogs.Single().Navigator.ShowDialogAsync<ConfirmViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Really?")).AsTask();
        await UI.Idle();

        fixture.Dialogs().Should().HaveCount(2);
        fixture.Window.Navigation.ModalStack.Should().HaveCount(1);
        await fixture.Press(VirtualKey.Escape);

        (await inner).Should().BeOfType<NavigationResult<Confirmation>.Cancelled>();
        NavigationFixture.Named<Label>(fixture.Dialogs().Single(), "Question").Text.Should().Be("Delete order 1?");
    });

    [Test]
    public Task Dialog_When_ItFollowsAnother_Then_ItShouldBeShown() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        for (var i = 0; i < 3; i++)
        {
            var result = fixture.Navigator.ShowDialogAsync<ConfirmViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Sure?")).AsTask();
            await UI.Until(() => fixture.Dialogs().Count == 1);
            NavigationFixture.Named<Button>(fixture.Dialogs().Single(), "Yes").SendClicked();
            (await result).Should().BeOfType<NavigationResult<Confirmation>.Completed>();
        }

        await UI.Idle();
        fixture.Window.Navigation.ModalStack.Should().BeEmpty();
    });

    [Test]
    public Task Dialog_When_TheAppHasAModalPageAboveIt_Then_ItShouldCloseBelow() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.HostPage.CurrentPage, "Delete"));
        var modal = new ContentPage { Title = "Modal" };
        await fixture.Window.Navigation.PushModalAsync(modal, false);

        await fixture.OpenOrder(2);
        fixture.Window.Navigation.ModalStack.Should().Contain(modal);
        await fixture.Window.Navigation.PopModalAsync(false);
        await UI.Until(() => fixture.Window.Navigation.ModalStack.Count == 0);

        fixture.Window.Navigation.ModalStack.Should().BeEmpty();
    });
}
