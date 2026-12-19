// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InteractionTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tests;

using System;
using System.Linq;
using System.Threading.Tasks;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using TUnit.Core;
using Sundew.Xaml.Interactions;

/// <summary>
/// The tester driven by a finger, a mouse and a keyboard: the same context menus and tooltips, whichever input asks.
/// </summary>
[NotInParallel]
public class InteractionTests
{
    private static readonly ContactRecognizerOptions Quick = ContactRecognizerOptions.Default with
    {
        HoldDuration = TimeSpan.FromMilliseconds(120),
        HelpLinger = TimeSpan.FromMilliseconds(150),
    };

    [Test]
    [Arguments(1)]
    [Arguments(-1)]
    public Task Swipe_When_SwipedSidewaysOnARow_Then_ItsContextMenuShouldOpen(int sign) => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var card = fixture.Card(0);

        fixture.Swipe(fixture.CenterOf(card), new Vector(sign * 60, 4));

        card.ContextMenu!.IsOpen.Should().BeTrue();
        fixture.ViewModel.Log[0].Input.Should().Be("Touch · swipe");
        fixture.ViewModel.Log[0].Text.Should().Be("Menu: Budget 2027.xlsx");
        card.RenderTransform.Should().BeNull("the row goes back when the swipe ends");
        card.ContextMenu.Close();
        return Task.CompletedTask;
    });

    [Test]
    public Task Swipe_When_TakenBackShortOfTheSwipeDistance_Then_NoMenuShouldOpen() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var card = fixture.Card(1);
        var from = fixture.CenterOf(card);
        var pointer = fixture.TouchDown(from);

        fixture.TouchDrag(pointer, from, new Vector(60, 0));
        card.Classes.Should().Contain(Interactions.SwipeArmedClass);
        Interactions.GetSwipeProgress(card).Should().Be(1);
        fixture.TouchDrag(pointer, from + new Vector(60, 0), new Vector(-45, 0));
        card.Classes.Should().NotContain(Interactions.SwipeArmedClass);
        fixture.TouchUp(pointer, from + new Vector(15, 0));

        card.ContextMenu!.IsOpen.Should().BeFalse();
        card.Classes.Should().NotContain(Interactions.SwipingClass);
        Interactions.GetSwipeProgress(card).Should().Be(0);
        return Task.CompletedTask;
    });

    [Test]
    public Task Swipe_When_DraggedVerticallyOnARow_Then_TheListShouldPanAndNoMenuShouldOpen() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show(height: 420);
        var card = fixture.Card(2);
        var scrollViewer = fixture.Named<ListBox>("FileList").GetVisualDescendants().OfType<ScrollViewer>().First();

        fixture.Swipe(fixture.CenterOf(card), new Vector(6, -120), steps: 12);

        scrollViewer.Offset.Y.Should().BeGreaterThan(50);
        card.ContextMenu!.IsOpen.Should().BeFalse();
        fixture.ViewModel.Log.Should().BeEmpty();
        return Task.CompletedTask;
    });

    [Test]
    public Task Swipe_When_StartedOnAButtonInTheRow_Then_TheRowMenuShouldOpenAndTheButtonShouldNotClick() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var card = fixture.Card(0);

        fixture.Swipe(fixture.CenterOf(fixture.Favorite(0)), new Vector(-70, 0));

        card.ContextMenu!.IsOpen.Should().BeTrue();
        fixture.ViewModel.Log.Should().NotContain(x => x.Text.StartsWith("Favorited", StringComparison.Ordinal));
        card.ContextMenu.Close();
        return Task.CompletedTask;
    });

    [Test]
    public Task Tap_When_TappingAButton_Then_ItShouldAct() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();

        fixture.Tap(fixture.CenterOf(fixture.Favorite(0)));

        fixture.ViewModel.Log.Should().ContainSingle().Which.Text.Should().Be("Favorited Budget 2027.xlsx");
        return Task.CompletedTask;
    });

    [Test]
    public Task Hold_When_HeldStillOnAToolbarButton_Then_ItsTooltipShouldShowAndItShouldNotAct() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        var sort = fixture.Named<Button>("SortButton");
        var pointer = fixture.TouchDown(fixture.CenterOf(sort));

        await TesterFixture.Wait(TimeSpan.FromMilliseconds(250));

        ToolTip.GetIsOpen(sort).Should().BeTrue();
        ToolTip.GetPlacement(sort).Should().Be(PlacementMode.Custom, "it is placed beside the finger");
        sort.IsPressed.Should().BeFalse("asking what a button does is not pressing it");
        fixture.TouchUp(pointer, fixture.CenterOf(sort));
        fixture.ViewModel.Log.Should().ContainSingle().Which.Should().Be(new Tester.LogEntry("Touch · hold", "Tooltip: Sort by name", "120 ms"));
        ToolTip.GetIsOpen(sort).Should().BeTrue("the tooltip lingers so that it can be read without the finger over it");

        await TesterFixture.Wait(TimeSpan.FromMilliseconds(400));
        ToolTip.GetIsOpen(sort).Should().BeFalse();
        ToolTip.GetPlacement(sort).Should().Be(PlacementMode.Pointer, "the placement the application set is given back");
    });

    [Test]
    public Task Hold_When_TheElementAlsoHasAContextMenu_Then_TheTooltipShouldTeachTheSwipeAndThePlatformMenuShouldStayShut() => Headless.Run(async () =>
    {
        // The default hold duration, longer than the 300 ms after which Avalonia turns a hold into a context request.
        using var fixture = TesterFixture.Show();
        var newButton = fixture.Named<Button>("NewButton");
        var pointer = fixture.TouchDown(fixture.CenterOf(newButton));

        await TesterFixture.Wait(TimeSpan.FromMilliseconds(700));

        newButton.ContextMenu!.IsOpen.Should().BeFalse();
        ToolTip.GetIsOpen(newButton).Should().BeTrue();
        var tip = ToolTip.GetTip(newButton).Should().BeOfType<StackPanel>().Subject;
        tip.Children.OfType<TextBlock>().Select(x => x.Text).Should().Equal("New document", "Swipe sideways for actions");
        fixture.TouchUp(pointer, fixture.CenterOf(newButton));
        fixture.ViewModel.Log.Should().ContainSingle().Which.Input.Should().Be("Touch · hold");
        newButton.ContextMenu.IsOpen.Should().BeFalse();
    });

    [Test]
    public Task Swipe_When_OnATextBoxWithText_Then_ItsOwnMenuShouldOpenWithoutMovingTheCaret() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var search = fixture.Named<TextBox>("SearchBox");
        search.Text = "quarterly budget plan";
        search.CaretIndex = 3;

        fixture.Swipe(fixture.CenterOf(search), new Vector(-60, 0));

        search.ContextFlyout!.IsOpen.Should().BeTrue("the theme's Cut, Copy and Paste menu answers the swipe");
        search.CaretIndex.Should().Be(3, "the drag did not drag the caret along, nor did letting go place it");
        fixture.ViewModel.Log.Should().ContainSingle().Which.Text.Should().Be("Menu: Search by file name");
        search.ContextFlyout.Hide();
        return Task.CompletedTask;
    });

    [Test]
    public Task Paste_When_ChosenFromTheMenuASwipeOpened_Then_TheCopiedTextShouldBeInserted() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show();
        fixture.UseOverlayPopups();
        var search = fixture.Named<TextBox>("SearchBox");
        search.Text = "quarterly budget plan";
        search.Focus();
        search.SelectionStart = 10;
        search.SelectionEnd = 16;
        search.Copy();
        await TesterFixture.Wait(TimeSpan.FromMilliseconds(100));
        search.CaretIndex = search.Text.Length;
        search.SelectionStart = search.SelectionEnd = search.Text.Length;

        fixture.Swipe(fixture.CenterOf(search), new Vector(-60, 0));
        var paste = fixture.Window.GetVisualDescendants().OfType<MenuItem>().Single(x => x.IsEffectivelyVisible && Equals(x.Header, "Paste"));
        paste.IsEffectivelyEnabled.Should().BeTrue();
        fixture.Tap(fixture.CenterOf(paste));
        await TesterFixture.Wait(TimeSpan.FromMilliseconds(100));

        search.Text.Should().Be("quarterly budget planbudget");
        search.ContextFlyout!.IsOpen.Should().BeFalse();
    });

    [Test]
    public Task Hold_When_OnATextBoxWithText_Then_ItsTooltipShouldShowWithoutSelectingAWord() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        var search = fixture.Named<TextBox>("SearchBox");
        search.Text = "quarterly budget plan";
        var finger = fixture.CenterOf(search);
        var pointer = fixture.TouchDown(finger);

        await TesterFixture.Wait(TimeSpan.FromMilliseconds(400));

        ToolTip.GetIsOpen(search).Should().BeTrue();
        search.SelectedText.Should().BeEmpty();
        search.ContextFlyout!.IsOpen.Should().BeFalse();
        fixture.TouchUp(pointer, finger);
        fixture.Tap(fixture.CenterOf(fixture.Card(4)));
        InputElement.GetIsHoldingEnabled(search.GetVisualDescendants().OfType<TextPresenter>().Single())
            .Should().BeTrue("the text box gets its long press back once another contact begins");
    });

    [Test]
    public Task Tap_When_OnATextBoxWithText_Then_ItShouldStillPlaceTheCaret() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var search = fixture.Named<TextBox>("SearchBox");
        search.Text = "quarterly budget plan";
        search.CaretIndex = 0;

        fixture.Tap(fixture.CenterOf(search));

        search.IsFocused.Should().BeTrue();
        search.CaretIndex.Should().BeGreaterThan(0);
        search.ContextFlyout!.IsOpen.Should().BeFalse();
        return Task.CompletedTask;
    });

    [Test]
    public Task Tap_When_OnATextBoxRightAfterAHoldShowedATooltip_Then_ItShouldStillPlaceTheCaret() => Headless.Run(async () =>
    {
        // The default hold, longer than the platform's own. Taken over at the hold, the release that would end the
        // platform's hold is not seen by it, and a hold it believes still on is canceled on whatever is pressed next.
        using var fixture = TesterFixture.Show();
        var sort = fixture.Named<Button>("SortButton");
        await fixture.Hold(fixture.CenterOf(sort), TimeSpan.FromMilliseconds(700));
        ToolTip.GetIsOpen(sort).Should().BeTrue();
        var search = fixture.Named<TextBox>("SearchBox");
        search.Text = "quarterly budget plan";
        search.CaretIndex = 0;

        fixture.Tap(fixture.CenterOf(search));

        search.CaretIndex.Should().BeGreaterThan(0, "a canceled hold puts a text box in touch selection, where a tap does not move the caret");
    });

    [Test]
    public Task SelectionHandle_When_LetGo_Then_TheMenuShouldCoverNeitherTheSelectionNorTheHandles() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        fixture.UseOverlayPopups();
        var search = fixture.Named<TextBox>("SearchBox");
        search.Text = "quarterly budget plan";
        var word = fixture.CenterOf(search) - new Vector((search.Bounds.Width / 2) - 40, 0);
        fixture.Tap(word);
        fixture.Tap(word);
        var handles = fixture.Window.GetVisualDescendants().OfType<TextSelectionHandle>().Where(x => x.IsEffectivelyVisible).ToList();
        var end = handles.OrderBy(x => x.TranslatePoint(default, fixture.Window)!.Value.X).Last();
        var grip = fixture.CenterOf(end);
        var pointer = fixture.TouchDown(grip);
        fixture.TouchDrag(pointer, grip, new Vector(30, 0));
        fixture.TouchUp(pointer, grip + new Vector(30, 0));
        Dispatcher.UIThread.RunJobs();

        var menu = fixture.Window.GetVisualDescendants().OfType<MenuFlyoutPresenter>().Single(x => x.IsEffectivelyVisible);
        var menuBounds = new Rect(menu.TranslatePoint(default, fixture.Window)!.Value, menu.Bounds.Size);
        var box = new Rect(search.TranslatePoint(default, fixture.Window)!.Value, search.Bounds.Size);
        foreach (var handle in fixture.Window.GetVisualDescendants().OfType<TextSelectionHandle>().Where(x => x.IsEffectivelyVisible))
        {
            var handleBounds = new Rect(handle.TranslatePoint(default, fixture.Window)!.Value, handle.Bounds.Size);
            menuBounds.Top.Should().BeLessThan(handleBounds.Bottom + 20, "it stays next to what it acts on");
            menuBounds.Intersects(handleBounds).Should().BeFalse("the handles stay in sight");
        }

        menuBounds.Intersects(box).Should().BeFalse("the selected text stays in sight");
        search.ContextFlyout!.Hide();
        return Task.CompletedTask;
    });

    [Test]
    public Task Layout_When_AsNarrowAsAPhone_Then_TheSearchBoxShouldBeWhollyInSightAndClearOfTheButtons() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show(width: 375, height: 812);
        var search = fixture.Named<TextBox>("SearchBox");
        var box = new Rect(search.TranslatePoint(default, fixture.Window)!.Value, search.Bounds.Size);

        box.Left.Should().BeGreaterThanOrEqualTo(0);
        box.Right.Should().BeLessThanOrEqualTo(375);
        box.Width.Should().BeGreaterThan(200, "there is room to see what is typed");
        foreach (var button in fixture.Named<StackPanel>("ToolButtons").Children)
        {
            new Rect(button.TranslatePoint(default, fixture.Window)!.Value, button.Bounds.Size).Intersects(box).Should().BeFalse();
        }

        fixture.Tap(fixture.CenterOf(search));
        search.IsFocused.Should().BeTrue();
        return Task.CompletedTask;
    });

    [Test]
    public Task Hold_When_TheModeIsPlatform_Then_ThePlatformShouldOpenTheMenuAndShowNoTooltip() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        Interactions.SetMode(fixture.View, InteractionMode.Platform);
        var card = fixture.Card(1);

        await fixture.Hold(fixture.CenterOf(card), TimeSpan.FromMilliseconds(450));

        card.ContextMenu!.IsOpen.Should().BeTrue("a long press is how the platform opens a menu for touch");
        ToolTip.GetIsOpen(card).Should().BeFalse();
        var entry = fixture.ViewModel.Log[0];
        (entry.Input, entry.Text).Should().Be(("Touch · hold", "Menu: Board meeting notes.docx"));
        card.ContextMenu.Close();
    });

    [Test]
    public Task ModePicker_When_DefaultIsPicked_Then_TheViewShouldBeInTheDefaultMode() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var picker = fixture.Named<ComboBox>("ModeBox");

        picker.SelectedIndex = 1;

        Interactions.GetMode(fixture.View).Should().Be(InteractionMode.Platform);
        fixture.Named<TextBlock>("TouchMenu").Text.Should().Be("Long press");
        fixture.ViewModel.Log.Should().ContainSingle().Which.Text.Should().Be("Platform");
        return Task.CompletedTask;
    });

    [Test]
    public Task Swipe_When_TheModeIsPlatformAndTheSwipeIsShort_Then_NothingShouldOpenOrRun() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        Interactions.SetMode(fixture.View, InteractionMode.Platform);
        var card = fixture.Card(2);
        var from = card.TranslatePoint(new Point(card.Bounds.Width - 60, card.Bounds.Height / 2), fixture.Window)!.Value;

        fixture.Swipe(from, new Vector(-60, 0));

        card.ContextMenu!.IsOpen.Should().BeFalse("the menu is the long press's in the platform mode");
        fixture.ViewModel.Files.Should().HaveCount(12);
        fixture.ViewModel.Log.Should().BeEmpty();
        card.RenderTransform.Should().BeNull("the row springs back");
        return Task.CompletedTask;
    });

    [Test]
    public Task LongSwipe_When_TheModeIsPlatform_Then_TheFileShouldStillBeDeleted() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        Interactions.SetMode(fixture.View, InteractionMode.Platform);
        var card = fixture.Card(2);
        var from = card.TranslatePoint(new Point(card.Bounds.Width - 60, card.Bounds.Height / 2), fixture.Window)!.Value;

        fixture.Swipe(from, new Vector(-((card.Bounds.Width / 2) + 20), 0));

        fixture.ViewModel.Files.Select(x => x.Name).Should().NotContain("Launch plan.pptx");
        fixture.ViewModel.Log.Select(x => x.Text).Should().Equal("Ran Delete on Launch plan.pptx", "Swipe left: Launch plan.pptx");
        card.ContextMenu!.IsOpen.Should().BeFalse();
        return Task.CompletedTask;
    });

    [Test]
    public Task LongSwipe_When_TheModeIsPlatformAndTheLongPressOpenedTheMenuFirst_Then_NothingShouldRun() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show();
        Interactions.SetMode(fixture.View, InteractionMode.Platform);
        var card = fixture.Card(2);
        var from = card.TranslatePoint(new Point(card.Bounds.Width - 60, card.Bounds.Height / 2), fixture.Window)!.Value;
        var pointer = fixture.TouchDown(from);
        await TesterFixture.Wait(TimeSpan.FromMilliseconds(450));
        card.ContextMenu!.IsOpen.Should().BeTrue();

        var by = new Vector(-((card.Bounds.Width / 2) + 20), 0);
        fixture.TouchDrag(pointer, from, by);
        fixture.TouchUp(pointer, from + by);

        fixture.ViewModel.Files.Should().HaveCount(12, "the finger that opened the menu is no longer a swipe");
        card.ContextMenu.Close();
    });

    [Test]
    public Task ModePicker_When_DefaultIsPicked_Then_TheMenuShouldNotBePromisedBehindTheRows() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();

        fixture.Named<ComboBox>("ModeBox").SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();

        var hint = ((Visual)fixture.Card(0).Parent!).GetVisualDescendants().OfType<PathIcon>();
        hint.Where(x => x.Classes.Contains("menu")).Should().OnlyContain(x => !x.IsVisible);
        hint.Where(x => x.Classes.Contains("action")).Should().OnlyContain(x => x.IsVisible);
        return Task.CompletedTask;
    });

    [Test]
    public Task Hold_When_ThereIsRoomAboveTheFinger_Then_TheTooltipShouldBeAboveIt() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        fixture.UseOverlayPopups();
        var favorite = fixture.Favorite(3);
        var finger = fixture.CenterOf(favorite);
        var pointer = fixture.TouchDown(finger);

        await TesterFixture.Wait(TimeSpan.FromMilliseconds(250));

        ToolTip.GetIsOpen(favorite).Should().BeTrue();
        var tip = fixture.ToolTipBounds();
        tip.Bottom.Should().BeApproximately(finger.Y - Quick.FingerClearance, 1, "it ends where the clearance above the finger starts");
        tip.Left.Should().BeLessThan(finger.X);
        tip.Right.Should().BeGreaterThan(finger.X, "it is centered over the finger");
        fixture.TouchUp(pointer, finger);
    });

    [Test]
    public Task Hold_When_TheFingerIsAtTheTopEdge_Then_TheTooltipShouldBeBesideItNotBelow() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        fixture.UseOverlayPopups();
        var share = fixture.Named<Button>("ShareButton");
        var finger = fixture.CenterOf(share);
        var pointer = fixture.TouchDown(finger);

        await TesterFixture.Wait(TimeSpan.FromMilliseconds(250));

        ToolTip.GetIsOpen(share).Should().BeTrue();
        var tip = fixture.ToolTipBounds();
        tip.Right.Should().BeApproximately(finger.X - Quick.FingerClearance, 1, "left of the finger, where a right hand does not cover it");
        tip.Top.Should().BeGreaterThanOrEqualTo(0);
        fixture.TouchUp(pointer, finger);
    });

    [Test]
    public Task Hold_When_TheFingerIsAtTheTopLeftCorner_Then_TheTooltipShouldBeRightOfIt() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        fixture.UseOverlayPopups();
        var sort = fixture.Named<Button>("SortButton");
        var finger = fixture.CenterOf(sort);
        var pointer = fixture.TouchDown(finger);

        await TesterFixture.Wait(TimeSpan.FromMilliseconds(250));

        var tip = fixture.ToolTipBounds();
        tip.Left.Should().BeApproximately(finger.X + Quick.FingerClearance, 1);
        fixture.TouchUp(pointer, finger);
    });

    [Test]
    public Task Tap_When_TheMouseLeftAHoverTooltip_Then_ItShouldClose() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        var sort = fixture.Named<Button>("SortButton");
        fixture.Window.MouseMove(fixture.CenterOf(sort), RawInputModifiers.None);
        await TesterFixture.Wait(TimeSpan.FromMilliseconds(700));
        ToolTip.GetIsOpen(sort).Should().BeTrue();

        fixture.Tap(fixture.CenterOf(fixture.Card(4)));

        ToolTip.GetIsOpen(sort).Should().BeFalse("the tooltip service closes it for a mouse or pen press, but not for a finger");
    });

    [Test]
    public Task LongSwipe_When_LeftPastTheActionDistance_Then_TheFileShouldBeDeletedWithoutTheMenu() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var card = fixture.Card(2);
        var from = new Point(card.Bounds.Width - 60, card.Bounds.Height / 2);
        from = card.TranslatePoint(from, fixture.Window)!.Value;

        fixture.Swipe(from, new Vector(-((card.Bounds.Width / 2) + 20), 0));

        fixture.ViewModel.Files.Select(x => x.Name).Should().NotContain("Launch plan.pptx");
        fixture.ViewModel.Log.Select(x => x.Text).Should().Equal("Ran Delete on Launch plan.pptx", "Swipe left: Launch plan.pptx");
        fixture.ViewModel.Log[1].Input.Should().Be("Touch · long swipe");
        card.ContextMenu!.IsOpen.Should().BeFalse();
        return Task.CompletedTask;
    });

    [Test]
    public Task LongSwipe_When_RightPastTheActionDistance_Then_TheFileShouldBeFavoritedWithoutTheMenu() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var card = fixture.Card(0);
        var from = card.TranslatePoint(new Point(60, card.Bounds.Height / 2), fixture.Window)!.Value;

        fixture.Swipe(from, new Vector((card.Bounds.Width / 2) + 20, 0));

        fixture.ViewModel.Log.Select(x => x.Text).Should().Equal("Favorited Budget 2027.xlsx", "Swipe right: Budget 2027.xlsx");
        fixture.ViewModel.Files.Should().HaveCount(12);
        card.ContextMenu!.IsOpen.Should().BeFalse();
        card.RenderTransform.Should().BeNull("the card goes back once the swipe is over");
        return Task.CompletedTask;
    });

    [Test]
    public Task Swipe_When_ItStopsInTheDetent_Then_TheMenuShouldOpenAndNothingShouldRun() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var card = fixture.Card(2);
        var from = card.TranslatePoint(new Point(card.Bounds.Width - 60, card.Bounds.Height / 2), fixture.Window)!.Value;
        var options = ContactRecognizerOptions.Default;

        fixture.Swipe(from, new Vector(-(options.SwipeDistance + options.SwipeActionDetent), 0));

        card.ContextMenu!.IsOpen.Should().BeTrue();
        fixture.ViewModel.Files.Should().HaveCount(12);
        fixture.ViewModel.Log.Should().ContainSingle().Which.Text.Should().Be("Menu: Launch plan.pptx");
        card.ContextMenu.Close();
        return Task.CompletedTask;
    });

    [Test]
    public Task LongSwipe_When_PastTheActionDistanceAndNotReleased_Then_TheRowShouldShowTheArmedAction() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var card = fixture.Card(2);
        var hint = card.GetVisualParent()!.GetVisualChildren().OfType<Border>().Single(x => x.Classes.Contains("swipe-hint"));
        var from = card.TranslatePoint(new Point(card.Bounds.Width - 60, card.Bounds.Height / 2), fixture.Window)!.Value;
        var pointer = fixture.TouchDown(from);

        fixture.TouchDrag(pointer, from, new Vector(-120, 0));
        Interactions.GetIsLeftSwipeActionArmed(card).Should().BeFalse();
        card.Classes.Should().Contain(Interactions.SwipeArmedClass, "until the action distance, letting go opens the menu");

        var by = new Vector(-((card.Bounds.Width / 2) + 20), 0);
        fixture.TouchDrag(pointer, from, by);

        Interactions.GetIsLeftSwipeActionArmed(card).Should().BeTrue();
        card.Classes.Should().Contain(Interactions.SwipeActionArmedClass).And.NotContain(Interactions.SwipeArmedClass);
        Dispatcher.UIThread.RunJobs();
        hint.Classes.Should().Contain("delete");

        fixture.TouchDrag(pointer, from + by, -by);
        fixture.TouchUp(pointer, from);
        fixture.ViewModel.Files.Should().HaveCount(12, "the swipe was taken back");
        return Task.CompletedTask;
    });

    [Test]
    public Task Hold_When_ItTurnsIntoASwipe_Then_TheTooltipShouldCloseAndTheMenuShouldOpen() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        var card = fixture.Card(3);
        var glyph = fixture.Glyph(3);
        var from = fixture.CenterOf(glyph);
        var pointer = fixture.TouchDown(from);

        await TesterFixture.Wait(TimeSpan.FromMilliseconds(250));
        ToolTip.GetIsOpen(glyph).Should().BeTrue();
        fixture.TouchDrag(pointer, from, new Vector(60, 0));
        fixture.TouchUp(pointer, from + new Vector(60, 0));

        ToolTip.GetIsOpen(glyph).Should().BeFalse();
        card.ContextMenu!.IsOpen.Should().BeTrue();
        fixture.ViewModel.Log.Select(x => x.Input).Should().Equal("Touch · swipe", "Touch · hold");
        card.ContextMenu.Close();
    });

    [Test]
    public Task Hold_When_OnAFileRow_Then_ItsTooltipShouldShowAndNothingShouldBeSelected() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        var card = fixture.Card(1);

        await fixture.Hold(fixture.CenterOf(card), TimeSpan.FromMilliseconds(250));

        fixture.ViewModel.Selection.SelectedItems.Should().BeEmpty("a tap selects; the hold only explains");
        fixture.ViewModel.Log[0].Text.Should().StartWith("Tooltip: Board meeting notes.docx");
    });

    [Test]
    public Task Tap_When_OnAFileRow_Then_ItShouldLookSelected() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var card = fixture.Card(1);

        fixture.Tap(fixture.CenterOf(card));

        fixture.ViewModel.Selection.SelectedItems.Select(x => x!.Name).Should().Equal("Board meeting notes.docx");
        var unselected = ((ISolidColorBrush)fixture.Card(0).Background!).Color;
        ((ISolidColorBrush)card.Background!).Color.Should().NotBe(unselected, "the card covers the list's own selection background");
        return Task.CompletedTask;
    });

    [Test]
    public Task Hold_When_OnTheUploadButton_Then_ItsMenuShouldOpenInsteadOfTheTooltipAndTheReleaseShouldNotClick() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        var upload = fixture.Named<Button>("UploadButton");

        await fixture.Hold(fixture.CenterOf(upload), TimeSpan.FromMilliseconds(250));

        upload.ContextMenu!.IsOpen.Should().BeTrue("the button keeps the hold for its menu");
        ToolTip.GetIsOpen(upload).Should().BeFalse();
        fixture.ViewModel.Log.Select(x => (x.Input, x.Text)).Should().Equal(
            [("Action", "Opened the Upload menu"), ("Touch · hold", "Hold: Upload files")],
            "the release that ended the hold is no click, so nothing was uploaded");
        upload.ContextMenu.Close();
    });

    [Test]
    public Task Hold_When_OnALogLine_Then_ItShouldBeCopied() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        fixture.Tap(fixture.CenterOf(fixture.Favorite(0)));
        var line = fixture.LogLine(0);

        await fixture.Hold(fixture.CenterOf(line), TimeSpan.FromMilliseconds(250));

        fixture.ViewModel.Log.Select(x => (x.Input, x.Text)).Should().Equal(
            ("Action", "Copied Favorited Budget 2027.xlsx"),
            ("Touch · hold", "Hold: Favorited Budget 2027.xlsx"),
            ("Action", "Favorited Budget 2027.xlsx"));
        line.ContextMenu!.IsOpen.Should().BeFalse();
    });

    [Test]
    public Task Hold_When_OnTheTimingOfALogLine_Then_ItShouldExplainItselfAndNothingShouldBeCopied() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        await fixture.Hold(fixture.CenterOf(fixture.Glyph(0)), TimeSpan.FromMilliseconds(250));
        var timing = fixture.LogLine(0).GetVisualDescendants().OfType<TextBlock>().Single(x => x.Classes.Contains("secondary"));

        await fixture.Hold(fixture.CenterOf(timing), TimeSpan.FromMilliseconds(250));

        ToolTip.GetIsOpen(timing).Should().BeTrue("the nearest element with a tooltip or a hold command decides");
        fixture.ViewModel.Log.Should().NotContain(x => x.Text.StartsWith("Copied", StringComparison.Ordinal));
    });

    [Test]
    public Task Swipe_When_TheHoldRanItsCommandFirst_Then_NoMenuShouldOpen() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        fixture.Tap(fixture.CenterOf(fixture.Favorite(0)));
        var line = fixture.LogLine(0);
        var from = fixture.CenterOf(line);
        var pointer = fixture.TouchDown(from);
        await TesterFixture.Wait(TimeSpan.FromMilliseconds(250));

        fixture.TouchDrag(pointer, from, new Vector(-80, 0));
        fixture.TouchUp(pointer, from + new Vector(-80, 0));

        line.ContextMenu!.IsOpen.Should().BeFalse("the hold already acted, so the finger is no swipe");
        fixture.ViewModel.Log.Count(x => x.Text.StartsWith("Copied", StringComparison.Ordinal)).Should().Be(1);
    });

    [Test]
    public Task Swipe_When_OnALogLineWithAHoldCommand_Then_ItsContextMenuShouldStillOpen() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        fixture.Tap(fixture.CenterOf(fixture.Favorite(0)));
        var line = fixture.LogLine(0);
        Interactions.GetHoldCommand(line).Should().NotBeNull();

        fixture.Swipe(fixture.CenterOf(line), new Vector(60, 0));

        line.ContextMenu!.IsOpen.Should().BeTrue();
        fixture.ViewModel.Log.Should().NotContain(x => x.Text.StartsWith("Copied", StringComparison.Ordinal));
        line.ContextMenu.Close();
        return Task.CompletedTask;
    });

    [Test]
    public Task Hold_When_TheModeIsPlatform_Then_TheHoldCommandShouldNotRunAndThePlatformMenuShouldOpen() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        Interactions.SetMode(fixture.View, InteractionMode.Platform);
        var upload = fixture.Named<Button>("UploadButton");

        await fixture.Hold(fixture.CenterOf(upload), TimeSpan.FromMilliseconds(450));

        upload.ContextMenu!.IsOpen.Should().BeTrue("a long press is how the platform opens a menu for touch");
        fixture.ViewModel.Log.Should().NotContain(x => x.Text == "Opened the Upload menu", "the hold is the platform's in the platform mode");
        upload.ContextMenu.Close();
    });

    [Test]
    public Task Hover_When_TheMouseRestsOnTheUploadButton_Then_ItsTooltipShouldStillShow() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show();
        var upload = fixture.Named<Button>("UploadButton");

        fixture.Window.MouseMove(fixture.CenterOf(upload), RawInputModifiers.None);
        await TesterFixture.Wait(TimeSpan.FromMilliseconds(700));

        ToolTip.GetIsOpen(upload).Should().BeTrue("the hold command takes the hold, not the tooltip");
        fixture.ViewModel.Log[0].Should().Be(new Tester.LogEntry("Mouse · hover", "Tooltip: Upload files", string.Empty));
        fixture.Window.MouseMove(new Point(500, 600), RawInputModifiers.None);
    });

    [Test]
    public Task Hover_When_TheCursorIsPutWhereAFingerWasLifted_Then_NoTooltipShouldShowUntilTheMouseIsMoved() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show();
        var tapped = fixture.Card(0);
        var other = fixture.Card(1);
        var finger = fixture.CenterOf(tapped);

        // As Windows does: the cursor is moved to where the finger was lifted, and the move repeated after a hit test.
        fixture.TouchUp(fixture.TouchDown(finger), finger);
        fixture.Window.MouseMove(finger, RawInputModifiers.None);
        fixture.Window.MouseMove(finger, RawInputModifiers.None);
        await TesterFixture.Wait(TimeSpan.FromMilliseconds(700));

        ToolTip.GetIsOpen(tapped).Should().BeFalse("nobody hovered; the cursor was put where the finger was");
        fixture.ViewModel.Log.Should().BeEmpty();

        var to = fixture.CenterOf(other);
        fixture.Window.MouseMove(to - new Point(20, 0), RawInputModifiers.None);
        fixture.Window.MouseMove(to, RawInputModifiers.None);
        await TesterFixture.Wait(TimeSpan.FromMilliseconds(700));

        ToolTip.GetIsOpen(other).Should().BeTrue("the mouse moved, so a person is hovering again");
        fixture.Window.MouseMove(new Point(500, 600), RawInputModifiers.None);
    });

    [Test]
    public Task Hold_When_ThePressIsOnTheGlyph_Then_TheNearestTooltipShouldShow() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        var glyph = fixture.Glyph(0);

        await fixture.Hold(fixture.CenterOf(glyph), TimeSpan.FromMilliseconds(250));

        ToolTip.GetIsOpen(glyph).Should().BeTrue();
        ToolTip.GetIsOpen(fixture.Card(0)).Should().BeFalse();
        fixture.ViewModel.Log[0].Text.Should().Be("Tooltip: Spreadsheet, 24 KB (Budget 2027.xlsx)");
    });

    [Test]
    public Task Tap_When_ATooltipLingers_Then_ItShouldClose() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick with { HelpLinger = TimeSpan.FromSeconds(10) });
        var sort = fixture.Named<Button>("SortButton");
        await fixture.Hold(fixture.CenterOf(sort), TimeSpan.FromMilliseconds(250));
        ToolTip.GetIsOpen(sort).Should().BeTrue();

        fixture.Tap(fixture.CenterOf(fixture.Card(4)));

        ToolTip.GetIsOpen(sort).Should().BeFalse();
    });

    [Test]
    public Task Swipe_When_OnASlider_Then_TheSliderShouldKeepTheDrag() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var slider = fixture.Named<Slider>("ZoomSlider");
        var thumb = slider.GetVisualDescendants().OfType<Thumb>().First();

        fixture.Swipe(fixture.CenterOf(thumb), new Vector(40, 0));

        slider.Value.Should().BeGreaterThan(100);
        fixture.ViewModel.Log.Should().BeEmpty();
        return Task.CompletedTask;
    });

    [Test]
    public Task RightClick_When_ClickingARow_Then_TheSameMenuShouldOpen() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var card = fixture.Card(0);

        fixture.RightClick(fixture.CenterOf(card));

        card.ContextMenu!.IsOpen.Should().BeTrue();
        fixture.ViewModel.Log[0].Should().Be(new Tester.LogEntry("Mouse · right", "Menu: Budget 2027.xlsx", string.Empty));
        card.ContextMenu.Close();
        return Task.CompletedTask;
    });

    [Test]
    public Task MenuKey_When_PressedOnAFocusedButton_Then_ItsMenuShouldOpen() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var newButton = fixture.Named<Button>("NewButton");
        newButton.Focus(NavigationMethod.Pointer);

        fixture.Window.KeyPressQwerty(PhysicalKey.ContextMenu, RawInputModifiers.None);
        fixture.Window.KeyReleaseQwerty(PhysicalKey.ContextMenu, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        newButton.ContextMenu!.IsOpen.Should().BeTrue();
        fixture.ViewModel.Log[0].Input.Should().Be("Keyboard · menu");
        newButton.ContextMenu.Close();
        return Task.CompletedTask;
    });

    [Test]
    public Task Hover_When_TheMouseRestsOnAButton_Then_ItsTooltipShouldShow() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show();
        var sort = fixture.Named<Button>("SortButton");

        fixture.Window.MouseMove(fixture.CenterOf(sort), RawInputModifiers.None);
        await TesterFixture.Wait(TimeSpan.FromMilliseconds(700));

        ToolTip.GetIsOpen(sort).Should().BeTrue();
        fixture.ViewModel.Log[0].Should().Be(new Tester.LogEntry("Mouse · hover", "Tooltip: Sort by name", string.Empty));
        fixture.Window.MouseMove(new Point(500, 600), RawInputModifiers.None);
    });

    [Test]
    [Arguments("")]
    [Arguments("quarterly budget plan")]
    public Task Hover_When_TheMouseRestsOnTheSearchBox_Then_ItsTooltipShouldShow(string text) => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show();
        var search = fixture.Named<TextBox>("SearchBox");
        search.Text = text;

        fixture.Window.MouseMove(fixture.CenterOf(search), RawInputModifiers.None);
        await TesterFixture.Wait(TimeSpan.FromMilliseconds(700));

        ToolTip.GetIsOpen(search).Should().BeTrue();
        fixture.Window.MouseMove(new Point(500, 600), RawInputModifiers.None);
    });

    [Test]
    [Arguments("")]
    [Arguments("quarterly budget plan")]
    public Task Hold_When_OnTheSearchBoxForTheUsualTime_Then_ItsTooltipShouldShow(string text) => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show();
        var search = fixture.Named<TextBox>("SearchBox");
        search.Text = text;
        var finger = fixture.CenterOf(search);
        var pointer = fixture.TouchDown(finger);

        await TesterFixture.Wait(TimeSpan.FromMilliseconds(700));

        ToolTip.GetIsOpen(search).Should().BeTrue();
        fixture.TouchUp(pointer, finger);
    });

    [Test]
    public Task Hold_When_SoonAfterATapOnATextBox_Then_TheTextBoxShouldHaveItAloneWithoutATooltip() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show();
        var search = fixture.Named<TextBox>("SearchBox");
        search.Text = "quarterly budget plan";
        var finger = fixture.CenterOf(search);
        fixture.Tap(finger);
        await TesterFixture.Wait(TimeSpan.FromMilliseconds(100));
        var pointer = fixture.TouchDown(finger);

        await TesterFixture.Wait(TimeSpan.FromMilliseconds(700));

        ToolTip.GetIsOpen(search).Should().BeFalse("the second press of a double tap is the text box's, not a request for help");
        search.SelectedText.Should().NotBeEmpty("the double tap selected a word");
        fixture.TouchUp(pointer, finger);
        search.ContextFlyout?.Hide();
    });

    [Test]
    public Task KeyboardFocus_When_TabbingToAButton_Then_ItsTooltipShouldShow() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var newButton = fixture.Named<Button>("NewButton");
        var upload = fixture.Named<Button>("UploadButton");
        newButton.Focus(NavigationMethod.Pointer);

        upload.Focus(NavigationMethod.Tab);
        Dispatcher.UIThread.RunJobs();

        ToolTip.GetIsOpen(upload).Should().BeTrue();
        fixture.ViewModel.Log[0].Should().Be(new Tester.LogEntry("Keyboard · focus", "Tooltip: Upload files", string.Empty));
        fixture.Named<Button>("SortButton").Focus(NavigationMethod.Tab);
        Dispatcher.UIThread.RunJobs();
        ToolTip.GetIsOpen(upload).Should().BeFalse();
        ToolTip.GetIsOpen(fixture.Named<Button>("SortButton")).Should().BeTrue();
        return Task.CompletedTask;
    });

    [Test]
    public Task Tap_When_OnAFileIcon_Then_TheFileShouldBeSelectedAlongWithTheOthers() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        fixture.Tap(fixture.CenterOf(fixture.Card(1)));

        fixture.Tap(fixture.CenterOf(fixture.Glyph(3)));

        SelectedNames(fixture).Should().Equal("Board meeting notes.docx", "Logo final final.svg");
        fixture.View.IsSelecting.Should().BeTrue();
        IsChecked(fixture.Glyph(3)).Should().BeTrue("a selected file's icon turns into a check while several are selected");
        IsChecked(fixture.Glyph(0)).Should().BeFalse();
        var entry = fixture.ViewModel.Log[0];
        (entry.Input, entry.Text).Should().Be(("Touch · tap", "Select: Logo final final.svg"));
        return Task.CompletedTask;
    });

    [Test]
    public Task Tap_When_SelectingSeveral_Then_ARowShouldBeAddedOrRemovedUntilNoneIsLeft() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        fixture.Tap(fixture.CenterOf(fixture.Glyph(0)));

        fixture.Tap(fixture.CenterOf(fixture.Card(2)));
        SelectedNames(fixture).Should().Equal("Budget 2027.xlsx", "Launch plan.pptx");

        fixture.Tap(fixture.CenterOf(fixture.Card(2)));
        SelectedNames(fixture).Should().Equal("Budget 2027.xlsx");

        fixture.Tap(fixture.CenterOf(fixture.Glyph(0)));
        SelectedNames(fixture).Should().BeEmpty();
        fixture.View.IsSelecting.Should().BeFalse("selecting several ends with the last file let go");
        IsChecked(fixture.Glyph(0)).Should().BeFalse();

        fixture.Tap(fixture.CenterOf(fixture.Card(1)));
        fixture.Tap(fixture.CenterOf(fixture.Card(2)));
        SelectedNames(fixture).Should().Equal(["Launch plan.pptx"], "a tap selects one file again");
        return Task.CompletedTask;
    });

    [Test]
    public Task Select_When_ChosenInTheMenuOfASwipedFile_Then_SeveralShouldBeSelectable() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show();
        var card = fixture.Card(1);
        fixture.Swipe(fixture.CenterOf(card), new Vector(70, 0));
        var select = fixture.Window.GetVisualDescendants().OfType<MenuItem>().Single(x => x.IsEffectivelyVisible && Equals(x.Header, "Select"));

        fixture.Tap(fixture.CenterOf(select));
        await TesterFixture.Wait(TimeSpan.FromMilliseconds(100));
        fixture.Tap(fixture.CenterOf(fixture.Card(4)));

        card.ContextMenu!.IsOpen.Should().BeFalse();
        SelectedNames(fixture).Should().Equal("Board meeting notes.docx", "Customer interviews.md");
        fixture.View.IsSelecting.Should().BeTrue();
    });

    [Test]
    public Task Hold_When_OnAFileIcon_Then_ItsTooltipShouldShowAndNothingShouldBeSelected() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        var glyph = fixture.Glyph(2);

        await fixture.Hold(fixture.CenterOf(glyph), TimeSpan.FromMilliseconds(250));

        ToolTip.GetIsOpen(glyph).Should().BeTrue();
        SelectedNames(fixture).Should().BeEmpty("a hold explains; only a tap selects");
        fixture.View.IsSelecting.Should().BeFalse();
    });

    [Test]
    public Task Hold_When_OnAFileIconAndTheModeIsPlatform_Then_TheMenuShouldOpenAndNothingShouldBeSelected() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        Interactions.SetMode(fixture.View, InteractionMode.Platform);
        var card = fixture.Card(2);

        await fixture.Hold(fixture.CenterOf(fixture.Glyph(2)), TimeSpan.FromMilliseconds(450));

        card.ContextMenu!.IsOpen.Should().BeTrue();
        SelectedNames(fixture).Should().BeEmpty();
        fixture.View.IsSelecting.Should().BeFalse();
        card.ContextMenu.Close();
    });

    [Test]
    public Task Swipe_When_StartedOnAFileIcon_Then_TheMenuShouldOpenAndNothingShouldBeSelected() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        var card = fixture.Card(3);

        fixture.Swipe(fixture.CenterOf(fixture.Glyph(3)), new Vector(70, 0));

        card.ContextMenu!.IsOpen.Should().BeTrue();
        SelectedNames(fixture).Should().BeEmpty();
        fixture.View.IsSelecting.Should().BeFalse();
        card.ContextMenu.Close();
        return Task.CompletedTask;
    });

    [Test]
    public Task Click_When_OnAFileIcon_Then_TheMouseShouldSelectSeveralTheSameWay() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        fixture.Click(fixture.CenterOf(fixture.Card(0)));

        fixture.Click(fixture.CenterOf(fixture.Glyph(2)));
        fixture.Click(fixture.CenterOf(fixture.Card(5)));

        SelectedNames(fixture).Should().Equal("Budget 2027.xlsx", "Launch plan.pptx", "Invoice 1043.pdf");
        fixture.ViewModel.Log.Select(x => x.Input).Should().Contain("Mouse · click");
        return Task.CompletedTask;
    });

    [Test]
    public Task Escape_When_SelectingWasStartedByAnIcon_Then_TheSelectionShouldBeCleared() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        fixture.Tap(fixture.CenterOf(fixture.Glyph(0)));

        Press(fixture, PhysicalKey.Escape);

        SelectedNames(fixture).Should().BeEmpty();
        fixture.View.IsSelecting.Should().BeFalse();
        return Task.CompletedTask;
    });

    [Test]
    public Task Escape_When_SelectingWasStartedFromTheMenu_Then_TheSelectionShouldBeCleared() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show();
        fixture.Swipe(fixture.CenterOf(fixture.Card(1)), new Vector(70, 0));
        var select = fixture.Window.GetVisualDescendants().OfType<MenuItem>().Single(x => x.IsEffectivelyVisible && Equals(x.Header, "Select"));
        fixture.Tap(fixture.CenterOf(select));
        await TesterFixture.Wait(TimeSpan.FromMilliseconds(100));

        Press(fixture, PhysicalKey.Escape);

        SelectedNames(fixture).Should().BeEmpty();
        fixture.View.IsSelecting.Should().BeFalse();
    });

    [Test]
    public Task Escape_When_PressedInTheSearchBoxWhileSelecting_Then_TheSelectionShouldBeKept() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        fixture.Tap(fixture.CenterOf(fixture.Glyph(0)));
        var search = fixture.Named<TextBox>("SearchBox");
        search.Focus();

        Press(fixture, PhysicalKey.Escape);

        SelectedNames(fixture).Should().Equal("Budget 2027.xlsx");
        fixture.View.IsSelecting.Should().BeTrue();
        return Task.CompletedTask;
    });

    [Test]
    public Task Arrows_When_SelectingSeveral_Then_TheyShouldMoveWithoutSelectingAndSpaceShouldAdd() => Headless.Run(() =>
    {
        using var fixture = TesterFixture.Show();
        fixture.Tap(fixture.CenterOf(fixture.Glyph(0)));

        Press(fixture, PhysicalKey.ArrowDown);
        Press(fixture, PhysicalKey.ArrowDown);
        SelectedNames(fixture).Should().Equal(["Budget 2027.xlsx"], "moving between files leaves the selection as it is");

        Press(fixture, PhysicalKey.Space);
        SelectedNames(fixture).Should().Equal("Budget 2027.xlsx", "Launch plan.pptx");
        return Task.CompletedTask;
    });

    [Test]
    public Task Hold_When_SelectingAndTheModeIsPlatform_Then_TheMenuShouldOpenAndTheSelectionShouldBeKept() => Headless.Run(async () =>
    {
        using var fixture = TesterFixture.Show(options: Quick);
        Interactions.SetMode(fixture.View, InteractionMode.Platform);
        fixture.Tap(fixture.CenterOf(fixture.Glyph(0)));

        await fixture.Hold(fixture.CenterOf(fixture.Card(2)), TimeSpan.FromMilliseconds(450));
        fixture.Card(2).ContextMenu!.IsOpen.Should().BeTrue();
        SelectedNames(fixture).Should().Equal(["Budget 2027.xlsx"], "the long press asked for the menu, not to add the file");
        fixture.Card(2).ContextMenu!.Close();

        await fixture.Hold(fixture.CenterOf(fixture.Card(0)), TimeSpan.FromMilliseconds(450));
        fixture.Card(0).ContextMenu!.IsOpen.Should().BeTrue();
        SelectedNames(fixture).Should().Equal(["Budget 2027.xlsx"], "nor to remove the file the menu is for");
        fixture.View.IsSelecting.Should().BeTrue();
        fixture.Card(0).ContextMenu!.Close();

        fixture.Tap(fixture.CenterOf(fixture.Card(3)));
        SelectedNames(fixture).Should().Equal(["Budget 2027.xlsx", "Logo final final.svg"], "a tap after the menu still adds");
    });

    private static void Press(TesterFixture fixture, PhysicalKey key)
    {
        fixture.Window.KeyPressQwerty(key, RawInputModifiers.None);
        fixture.Window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static string[] SelectedNames(TesterFixture fixture)
        => fixture.ViewModel.Selection.SelectedIndexes.Order().Select(x => fixture.ViewModel.Files[x].Name).ToArray();

    private static bool IsChecked(Border glyph)
        => glyph.GetVisualDescendants().OfType<PathIcon>().Single(x => x.Classes.Contains("check")).IsEffectivelyVisible;
}
