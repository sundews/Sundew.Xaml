// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogPresenterTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tests.Navigation;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using AwesomeAssertions;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;
using Sundew.Xaml.Development.Tests.Navigation;
using Sundew.Xaml.Navigation;
using TUnit.Core;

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

        await Input.Press(Key.Left, true);
        fixture.Session.CanGoBack.Should().BeTrue();
        fixture.Dialogs().Should().HaveCount(1);
        await Input.Press(Key.Left, true);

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

        await Input.Press(Key.Escape);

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
            if (dialog is Window window)
            {
                await Input.PressCloseButton(window);
                return;
            }

            await Input.Press(Key.Escape);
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
        await Input.Press(Key.Left, true);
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
        delete.Focus();
        await NavigationFixture.Click(delete);
        var overlay = fixture.Dialogs().Single();
        overlay.RenderSize.Should().Be(fixture.Host.RenderSize);

        var focused = new List<string?>();
        for (var i = 0; i < 6; i++)
        {
            await Input.Press(Key.Tab);
            focused.Add(NavigationFixture.FocusedName());
        }

        focused.Should().Equal("Reason", "Yes", "No", "More", "Reason", "Yes");
        await Input.Press(Key.Escape);
        NavigationFixture.FocusedName().Should().Be("Delete", "the keyboard goes on where it was");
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
        await Input.Press(Key.Escape);

        (await inner).Should().BeOfType<NavigationResult<Confirmation>.Cancelled>();
        NavigationFixture.Named<TextBlock>(fixture.Dialogs().Single(), "Question").Text.Should().Be("Delete order 1?");
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task Escape_When_ThePageHasACancelButton_Then_TheButtonShouldGetIt(bool useOverlay) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay), configure: x => x.AddView<CancelViewModel>(_ => CancelViewModel.CreateView(true)));
        await fixture.OpenOrder(1);
        var result = fixture.Navigator.ShowDialogAsync<CancelViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Sure?")).AsTask();
        await UI.Idle();

        await Input.Press(Key.Escape);

        (await result.WaitAsync(TimeSpan.FromSeconds(5))).Should().BeOfType<NavigationResult<Confirmation>.Completed>().Which.Result.IsConfirmed.Should().BeFalse();
        fixture.Dialogs().Should().BeEmpty();
    });

    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public Task CancelButton_When_ItHasNoCommand_Then_ItShouldCloseTheDialog(bool useOverlay, bool useEscape) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay), configure: x => x.AddView<CancelViewModel>(_ => CancelViewModel.CreateView(false)));
        await fixture.OpenOrder(1);
        var result = fixture.Navigator.ShowDialogAsync<CancelViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Sure?")).AsTask();
        await UI.Idle();

        await (useEscape ? Input.Press(Key.Escape) : NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Dialogs().Single(), "Cancel")));

        (await result.WaitAsync(TimeSpan.FromSeconds(5))).Should().BeOfType<NavigationResult<Confirmation>.Cancelled>();
        fixture.Dialogs().Should().BeEmpty();
    });

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task View_When_ItsDataTemplateIsInTheWindowOfThePage_Then_TheDialogShouldFindIt(bool useOverlay) => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: Create(useOverlay));
        var text = new FrameworkElementFactory(typeof(TextBlock));
        text.SetValue(TextBlock.TextProperty, "Templated");
        fixture.Host.Resources.Add(new DataTemplateKey(typeof(CancelViewModel)), new DataTemplate(typeof(CancelViewModel)) { VisualTree = text });

        var result = fixture.Navigator.ShowDialogAsync<CancelViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Sure?")).AsTask();
        await UI.Idle();

        result.IsCompleted.Should().BeFalse();
        NavigationFixture.Descendants(fixture.Dialogs().Single()).OfType<TextBlock>().Single(x => x.Text == "Templated").IsLoaded.Should().BeTrue();
    });

    [Test]
    public Task Overlay_When_EnterIsPressed_Then_TheDefaultButtonBelowShouldNotGetIt() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: new OverlayDialogPresenter());
        await fixture.OpenOrder(1);
        var clicks = 0;
        fixture.Window.Content = null;
        var button = new Button { Content = "Default", IsDefault = true };
        button.Click += (_, _) => clicks++;
        fixture.Window.Content = new DockPanel { Children = { button, fixture.Host } };
        Input.Activate(fixture.Window);
        await UI.Idle();
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        NavigationFixture.Named<TextBox>(fixture.Dialogs().Single(), "Reason").Focus();

        await Input.Press(Key.Enter);
        clicks.Should().Be(0);
        await Input.Press(Key.Escape);
        NavigationFixture.Named<TextBox>(fixture.Host, "Note").Focus();
        await Input.Press(Key.Enter);

        clicks.Should().Be(1);
    });

    [Test]
    public Task Overlay_When_SomethingBelowWantsTheKeyboard_Then_ItShouldNotGetIt() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: new OverlayDialogPresenter());
        await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        var dialogNavigator = fixture.Navigator.CurrentPage!.Dialogs.Single().Navigator;
        NavigationFixture.Named<TextBox>(fixture.Dialogs().Single(), "Reason").Focus();
        _ = dialogNavigator.ShowDialogAsync<ConfirmViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Really?")).AsTask();
        await UI.Idle();
        var newest = fixture.Dialogs()[^1];
        newest.IsKeyboardFocusWithin.Should().BeTrue();

        NavigationFixture.Named<TextBox>(fixture.Host, "Note").Focus();
        newest.IsKeyboardFocusWithin.Should().BeTrue();
        NavigationFixture.Named<TextBox>(fixture.Dialogs()[0], "Reason").Focus();
        newest.IsKeyboardFocusWithin.Should().BeTrue();
        await Input.Press(Key.Escape);
        NavigationFixture.FocusedName().Should().Be("Reason");
        await Input.Press(Key.Escape);
        NavigationFixture.Named<TextBox>(fixture.Host, "Note").Focus();
        NavigationFixture.FocusedName().Should().Be("Note");
    });

    [Test]
    public Task Overlay_When_TheWindowIsResized_Then_ItShouldStillCoverIt() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: new OverlayDialogPresenter());
        await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));

        fixture.Window.Width = 800;
        await UI.Idle();

        fixture.Dialogs().Single().RenderSize.Should().Be(new Size(800, 700));
    });

    [Test]
    public Task Overlay_When_ItOpens_Then_ItsPageShouldInheritFromTheWindow() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: new OverlayDialogPresenter());
        fixture.Window.Foreground = Brushes.Red;
        fixture.Window.FontSize = 20;
        await fixture.OpenOrder(1);

        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));

        var question = NavigationFixture.Named<TextBlock>(fixture.Dialogs().Single(), "Question");
        question.Foreground.Should().Be(Brushes.Red);
        fixture.Window.Foreground = Brushes.Blue;
        question.Foreground.Should().Be(Brushes.Blue, "it can change while the dialog is there");
        TextElement.GetFontSize(NavigationFixture.Descendants(fixture.Dialogs().Single()).OfType<ConfirmView>().Single()).Should().Be(20);
    });

#pragma warning disable WPF0001 // The theme mode is experimental.
    [Test]
    public Task Overlay_When_TheWindowHasADarkTheme_Then_ItShouldHaveItsColors() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show(presenter: new OverlayDialogPresenter());
        fixture.Window.ThemeMode = ThemeMode.Dark;
        await fixture.OpenOrder(1);

        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));

        fixture.Window.Background.ToString().Should().Be("#00FFFFFF", "the window itself can be seen through");
        var overlay = fixture.Dialogs().Single();
        NavigationFixture.Descendants(overlay).OfType<Border>().First().Background.ToString().Should().Be("#FF202020");
        NavigationFixture.Named<TextBlock>(overlay, "Question").Foreground.ToString().Should().Be("#FFFFFFFF");
    });
#pragma warning restore WPF0001

    [Test]
    public Task Window_When_ItOpens_Then_ItShouldFitTheDialogAndBelongToTheOwner() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        var delete = NavigationFixture.Named<Button>(fixture.Host, "Delete");
        delete.Focus();

        // WPF moves a dialog to the nearest screen, so the owner has to be on one.
        (fixture.Window.Left, fixture.Window.Top) = (50, 0);
        await NavigationFixture.Click(delete);

        var window = (Window)fixture.Dialogs().Single();
        window.Title.Should().Be("Owner");
        Input.IsEnabled(fixture.Window).Should().BeFalse("only the dialog can be used");
        var view = NavigationFixture.Descendants(window).OfType<ConfirmView>().Single();
        view.ActualWidth.Should().BeInRange(200, 500);
        view.ActualHeight.Should().BeInRange(100, 400);
        view.DesiredSize.Should().Be(view.RenderSize);
        (window.Left + (window.ActualWidth / 2)).Should().BeApproximately(fixture.Window.Left + 300, 2);
        (window.Top + (window.ActualHeight / 2)).Should().BeApproximately(fixture.Window.Top + 350, 2);
        await Input.Press(Key.Tab);
        NavigationFixture.FocusedName().Should().Be("Reason");

        await NavigationFixture.Click(NavigationFixture.Named<Button>(window, "Yes"));
        Input.IsEnabled(fixture.Window).Should().BeTrue();
        NavigationFixture.FocusedName().Should().Be("Delete", "the keyboard goes on where it was");
    });

    [Test]
    public Task Window_When_APageHasTwoDialogs_Then_ItsWindowShouldBeUsableWhenBothAreClosed() => UI.Run(async () =>
    {
        await using var fixture = await NavigationFixture.Show();
        await fixture.OpenOrder(1);
        var first = fixture.Navigator.ShowDialogAsync<ConfirmViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("One?")).AsTask();
        var second = fixture.Navigator.ShowDialogAsync<ConfirmViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters("Two?")).AsTask();
        await UI.Idle();
        fixture.Dialogs().Should().HaveCount(2);

        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Dialogs()[0], "Yes"));
        Input.IsEnabled(fixture.Window).Should().BeFalse();
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Dialogs()[0], "Yes"));

        Input.IsEnabled(fixture.Window).Should().BeTrue();
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5));
    });

    [Test]
    public Task Window_When_ItsOwnerIsClosed_Then_ItShouldCloseToo() => UI.Run(async () =>
    {
        var store = new MemoryStore();
        await using var fixture = await NavigationFixture.Show(store);
        await fixture.OpenOrder(1);
        await NavigationFixture.Click(NavigationFixture.Named<Button>(fixture.Host, "Delete"));
        var window = (Window)fixture.Dialogs().Single();

        await NavigationFixture.Close(fixture.Window);

        window.IsVisible.Should().BeFalse();
        store.Saves.Should().Be(1);
        store.Session.Should().Contain("confirm");
        fixture.Navigator.CurrentPage!.Dialogs.Should().HaveCount(1, "it is there again after a restart");
    });

    private static DialogPresenter Create(bool useOverlay)
    {
        return useOverlay ? new OverlayDialogPresenter() : new WindowDialogPresenter();
    }
}
