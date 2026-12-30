// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogPresenterTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tests.Navigation;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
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

/// <summary>
/// The same dialog in a window and in an overlay.
/// </summary>
[NotInParallel]
public class DialogPresenterTests
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task ShowDialog_When_ItIsAnswered_Then_TheOpenerShouldGetTheResult(bool useOverlay) => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        var order = await fixture.OpenOrder(1);

        NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        var root = Dialogs(fixture, useOverlay).Single();
        root.Should().BeAssignableTo(useOverlay ? typeof(Panel) : typeof(Window));
        NavigationFixture.Named<TextBlock>(root, "Question").Text.Should().Be("Delete order 1?");
        NavigationFixture.Click(NavigationFixture.Named<Button>(root, "Yes"));

        order.Answer.Should().Be("Yes");
        Dialogs(fixture, useOverlay).Should().BeEmpty();
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Back_When_TheDialogHasAHistory_Then_ItShouldGoBackFirstAndThenClose(bool useOverlay) => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        var order = await fixture.OpenOrder(1);
        NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        var root = Dialogs(fixture, useOverlay).Single();
        var window = root as Window ?? fixture.Window;
        NavigationFixture.Click(NavigationFixture.Named<Button>(root, "More"));
        root.GetVisualDescendants().OfType<ConfirmDetailsView>().Should().NotBeEmpty();

        fixture.PressBack(window);
        fixture.Session.CanGoBack.Should().BeTrue();
        Dialogs(fixture, useOverlay).Should().HaveCount(1);
        fixture.PressBack(window);

        Dialogs(fixture, useOverlay).Should().BeEmpty();
        order.Answer.Should().Be("Closed without an answer");
        ((OrderViewModel)fixture.Navigator.CurrentPage!.ViewModel).Should().BeSameAs(order, "only the dialog is left");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Escape_When_ItIsPressed_Then_TheDialogShouldClose(bool useOverlay) => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        var order = await fixture.OpenOrder(1);
        NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        var root = Dialogs(fixture, useOverlay).Single();

        fixture.Press(root as Window ?? fixture.Window, Key.Escape, PhysicalKey.Escape);

        order.Answer.Should().Be("Closed without an answer");
        Dialogs(fixture, useOverlay).Should().BeEmpty();
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Close_When_APageOfTheDialogRefuses_Then_TheDialogShouldStay(bool useOverlay) => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        await fixture.OpenOrder(1);
        var result = fixture.Navigator.ShowDialogAsync<LockedViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Sure?")).AsTask();
        Dispatcher.UIThread.RunJobs();
        var locked = (LockedViewModel)fixture.Navigator.CurrentPage!.Dialogs.Single().Navigator.CurrentPage!.ViewModel;
        var root = Dialogs(fixture, useOverlay).Single();

        Close(root);
        result.IsCompleted.Should().BeFalse();
        Dialogs(fixture, useOverlay).Should().HaveCount(1);
        locked.IsLocked = false;
        Close(root);

        (await result).Should().BeOfType<NavigationResult<Confirmation>.Cancelled>();
        Dialogs(fixture, useOverlay).Should().BeEmpty();

        void Close(Visual dialog)
        {
            if (dialog is Window window)
            {
                window.Close();
                Dispatcher.UIThread.RunJobs();
            }
            else
            {
                fixture.Press(fixture.Window, Key.Escape, PhysicalKey.Escape);
            }
        }
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Page_When_ItIsLeftUnderADialog_Then_TheDialogShouldGo(bool useOverlay) => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        await fixture.OpenOrder(1);
        NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));

        await fixture.OpenOrder(2);

        Dialogs(fixture, useOverlay).Should().BeEmpty();
        fixture.Window.OwnedWindows.Should().BeEmpty();
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Restore_When_ADialogWasOpen_Then_ItShouldOpenWithTheWindow(bool useOverlay) => Headless.Run(async () =>
    {
        var store = new MemoryStore();
        using (var fixture = await NavigationFixture.Show(store, presenter: Create(useOverlay)))
        {
            await fixture.OpenOrder(1);
            NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
            var root = Dialogs(fixture, useOverlay).Single();
            NavigationFixture.Named<TextBox>(root, "Reason").Text = "Out of stock";
            NavigationFixture.Click(NavigationFixture.Named<Button>(root, "More"));
            fixture.Window.Close();
            Dialogs(fixture, false).Should().BeEmpty();
        }

        // Restored before its window is opened, as an app does that starts.
        using var restored = await NavigationFixture.Show(store, presenter: Create(useOverlay));
        var restoredRoot = Dialogs(restored, useOverlay).Single();
        restoredRoot.GetVisualDescendants().OfType<ConfirmDetailsView>().Should().NotBeEmpty();
        restored.PressBack(restoredRoot as Window ?? restored.Window);
        NavigationFixture.Named<TextBox>(restoredRoot, "Reason").Text.Should().Be("Out of stock");
        NavigationFixture.Click(NavigationFixture.Named<Button>(restoredRoot, "Yes"));

        ((OrderViewModel)restored.Navigator.CurrentPage!.ViewModel).Answer.Should().Be("Yes, after a restart");
        Dialogs(restored, useOverlay).Should().BeEmpty();
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Dialog_When_ItsPageMovesToAnotherWindow_Then_ItShouldFollow(bool useOverlay) => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        var order = await fixture.OpenOrder(1);
        NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        fixture.Window.Close();
        Dispatcher.UIThread.RunJobs();

        var window = fixture.CreateWindow(new NavigationHost { Navigator = fixture.Navigator });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var root = useOverlay ? OverlaysOf(window).Single() : window.OwnedWindows.Single();
        NavigationFixture.Click(NavigationFixture.Named<Button>(root, "No"));

        order.Answer.Should().Be("No");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Dialog_When_ItsFirstPageAnswersAtOnce_Then_NothingShouldBeShown(bool useOverlay) => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        await fixture.OpenOrder(1);

        var result = await fixture.Navigator.ShowDialogAsync<HastyViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Sure?"));

        result.Should().BeOfType<NavigationResult<Confirmation>.Completed>();
        Dialogs(fixture, useOverlay).Should().BeEmpty();
    });

    [Test]
    public Task Overlay_When_ItIsOpen_Then_OnlyTheDialogShouldBeUsable() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show(presenter: new OverlayDialogPresenter());
        await fixture.OpenOrder(1);
        var delete = NavigationFixture.Named<Button>(fixture.Host, "Delete");
        delete.Focus();
        NavigationFixture.Click(delete);
        var overlay = Dialogs(fixture, true).Single();
        overlay.Bounds.Size.Should().Be(new Size(600, 700));

        var focused = new List<string?>();
        for (var i = 0; i < 6; i++)
        {
            fixture.Press(fixture.Window, Key.Tab, PhysicalKey.Tab);
            focused.Add(((Control)fixture.Window.FocusManager!.GetFocusedElement()!).Name);
        }

        focused.Should().Equal("Reason", "Yes", "No", "More", "Reason", "Yes");
        fixture.Window.InputHitTest(new Point(20, 20)).Should().BeSameAs(overlay, "the page below gets no clicks");
        fixture.Press(fixture.Window, Key.Escape, PhysicalKey.Escape);
        delete.IsFocused.Should().BeTrue("the keyboard goes on where it was");
    });

    [Test]
    public Task Overlay_When_ADialogOpensAnother_Then_TheNewerShouldBeOnTop() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show(presenter: new OverlayDialogPresenter());
        await fixture.OpenOrder(1);
        NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        var dialogNavigator = fixture.Navigator.CurrentPage!.Dialogs.Single().Navigator;
        var inner = dialogNavigator.ShowDialogAsync<ConfirmViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Really?")).AsTask();
        Dispatcher.UIThread.RunJobs();

        Dialogs(fixture, true).Should().HaveCount(2);
        fixture.Press(fixture.Window, Key.Escape, PhysicalKey.Escape);

        (await inner).Should().BeOfType<NavigationResult<Confirmation>.Cancelled>();
        NavigationFixture.Named<TextBlock>(Dialogs(fixture, true).Single(), "Question").Text.Should().Be("Delete order 1?");
    });

    [Test]
    public Task Window_When_TheOwnerIsHidden_Then_ItShouldOpenWithTheOwner() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        var order = await fixture.OpenOrder(1);
        fixture.Window.Hide();

        NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        fixture.Window.OwnedWindows.Should().BeEmpty();
        fixture.Window.Show();
        Dispatcher.UIThread.RunJobs();

        NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Window.OwnedWindows.Single(), "Yes"));
        order.Answer.Should().StartWith("Yes");
    });

    [Test]
    public Task Window_When_ItOpens_Then_ItShouldFitTheDialogAndBelongToTheOwner() => Headless.Run(async () =>
    {
        using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));

        var window = (Window)Dialogs(fixture, false).Single();

        window.Owner.Should().BeSameAs(fixture.Window);
        window.Title.Should().Be("Owner");
        window.ClientSize.Width.Should().BeLessThan(500);
        window.ClientSize.Height.Should().BeLessThan(400);
        window.GetVisualDescendants().OfType<ConfirmView>().Single().Bounds.Size.Should().Be(window.ClientSize);
    });

    private static DialogPresenter Create(bool useOverlay)
    {
        return useOverlay ? new OverlayDialogPresenter() : new WindowDialogPresenter();
    }

    private static IReadOnlyList<Visual> Dialogs(NavigationFixture fixture, bool useOverlay)
    {
        Dispatcher.UIThread.RunJobs();
        return useOverlay ? OverlaysOf(fixture.Window) : fixture.Window.OwnedWindows.SelectMany(x => x.OwnedWindows.Prepend(x)).ToArray();
    }

    private static IReadOnlyList<Visual> OverlaysOf(Window window)
    {
        return OverlayLayer.GetOverlayLayer(window)!.Children.ToArray();
    }
}
