// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ContactRecognizerTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions.Primitives.Tests;

using System;
using AwesomeAssertions;
using TUnit.Core;

/// <summary>
/// How one touch or pen contact is told to be a tap, a swipe for the context menu, a hold for help, or something to
/// leave to others.
/// </summary>
public class ContactRecognizerTests
{
    private const double RowWidth = 300;

    private static readonly ContactPoint Origin = new(100, 100);

    private static readonly TimeSpan Start = TimeSpan.FromSeconds(10);

    private static readonly ContactRecognizerOptions Options = ContactRecognizerOptions.Default;

    [Test]
    public void Release_When_TheContactDidNotMove_Then_ItShouldBeATap()
    {
        var recognizer = Pressed();

        var release = recognizer.Release(Origin);

        release.Should().Be(ContactRelease.Tap);
    }

    [Test]
    public void Release_When_TheContactMovedWithinTheSlop_Then_ItShouldStillBeATap()
    {
        var recognizer = Pressed();
        recognizer.Move(At(Options.Slop - 1, 2)).Should().Be(ContactChange.None);

        var release = recognizer.Release(At(Options.Slop - 1, 2));

        release.Should().Be(ContactRelease.Tap);
    }

    [Test]
    [Arguments(1)]
    [Arguments(-1)]
    public void Release_When_SwipedSidewaysPastTheSwipeDistance_Then_TheContextMenuShouldBeAskedFor(int sign)
    {
        var recognizer = Pressed();

        recognizer.Move(At(sign * 12, 1)).Should().Be(ContactChange.SwipeStarted);
        recognizer.Move(At(sign * Options.SwipeDistance, 4)).Should().Be(ContactChange.SwipeMoved);
        recognizer.IsArmed.Should().BeTrue();
        recognizer.Direction.Should().Be(sign > 0 ? SwipeDirection.Right : SwipeDirection.Left);
        var release = recognizer.Release(At(sign * Options.SwipeDistance, 4));

        release.Should().Be(ContactRelease.ContextMenu);
    }

    [Test]
    public void Release_When_TheSwipeWasTakenBackShortOfTheSwipeDistance_Then_NothingShouldBeAskedFor()
    {
        var recognizer = Pressed();
        recognizer.Move(At(Options.SwipeDistance + 10, 0));
        recognizer.IsArmed.Should().BeTrue();

        recognizer.Move(At(Options.SwipeDistance - 20, 0));
        var release = recognizer.Release(At(Options.SwipeDistance - 20, 0));

        release.Should().Be(ContactRelease.SwipeCanceled);
    }

    [Test]
    public void Move_When_TheDragIsSteeperThanTheDirectionRatio_Then_TheContactShouldBeLeftToOthers()
    {
        var recognizer = Pressed();

        var change = recognizer.Move(At(10, 20));

        change.Should().Be(ContactChange.Yielded);
        recognizer.State.Should().Be(ContactState.Yielded);
        recognizer.Release(At(10, 80)).Should().Be(ContactRelease.None);
    }

    [Test]
    public void Move_When_TheSwipeDriftsVerticallyAfterStarting_Then_ItShouldStayASwipe()
    {
        var recognizer = Pressed();
        recognizer.Move(At(15, 2));

        recognizer.Move(At(Options.SwipeDistance, 30)).Should().Be(ContactChange.SwipeMoved);

        recognizer.IsArmed.Should().BeTrue();
    }

    [Test]
    public void Move_When_TheElementHasNoContextMenu_Then_ASidewaysDragShouldBeLeftToOthers()
    {
        var recognizer = new ContactRecognizer(Options);
        recognizer.Press(Origin, Start, canSwipeForMenu: false, canHelp: true);

        var change = recognizer.Move(At(30, 0));

        change.Should().Be(ContactChange.Yielded);
    }

    [Test]
    public void Press_When_TheElementHasNeitherAContextMenuNorATooltip_Then_TheContactShouldBeLeftToOthers()
    {
        var recognizer = new ContactRecognizer(Options);

        recognizer.Press(Origin, Start, canSwipeForMenu: false, canHelp: false);

        recognizer.State.Should().Be(ContactState.Yielded);
        recognizer.HoldDeadline.Should().BeNull();
    }

    [Test]
    public void TryHold_When_HeldStillForTheHoldDuration_Then_HelpShouldBegin()
    {
        var recognizer = Pressed();

        recognizer.TryHold(Start + Options.HoldDuration - TimeSpan.FromMilliseconds(1)).Should().Be(ContactHold.None);
        var held = recognizer.TryHold(Start + Options.HoldDuration);

        held.Should().Be(ContactHold.Help);
        recognizer.State.Should().Be(ContactState.Helping);
    }

    [Test]
    public void TryHold_When_TheElementHasAHoldAction_Then_TheActionShouldBeAskedForInsteadOfHelp()
    {
        var recognizer = new ContactRecognizer(Options);
        recognizer.Press(Origin, Start, canSwipeForMenu: true, ContactHold.Action, SwipeActions.None, RowWidth);

        recognizer.TryHold(Start + Options.HoldDuration - TimeSpan.FromMilliseconds(1)).Should().Be(ContactHold.None);
        var held = recognizer.TryHold(Start + Options.HoldDuration);

        held.Should().Be(ContactHold.Action);
        recognizer.State.Should().Be(ContactState.Held);
        recognizer.HoldDeadline.Should().BeNull("a hold acts once");
    }

    [Test]
    public void Press_When_TheElementHasOnlyAHoldAction_Then_TheContactShouldBeFollowed()
    {
        var recognizer = new ContactRecognizer(Options);

        recognizer.Press(Origin, Start, canSwipeForMenu: false, ContactHold.Action, SwipeActions.None, RowWidth);

        recognizer.State.Should().Be(ContactState.Pressed);
        recognizer.HoldDeadline.Should().Be(Start + Options.HoldDuration);
    }

    [Test]
    public void Move_When_SwipingSidewaysAfterTheHoldActionRan_Then_NothingMoreShouldBeAskedFor()
    {
        var recognizer = new ContactRecognizer(Options);
        recognizer.Press(Origin, Start, canSwipeForMenu: true, ContactHold.Action, SwipeActions.Left, RowWidth);
        recognizer.TryHold(Start + Options.HoldDuration);

        recognizer.Move(At(-20, 0)).Should().Be(ContactChange.None);
        recognizer.Move(At(-RowWidth, 0)).Should().Be(ContactChange.None);
        recognizer.PeekOffset.Should().Be(0);
        var release = recognizer.Release(At(-RowWidth, 0));

        release.Should().Be(ContactRelease.HoldReleased, "the hold already acted, so the release is neither a tap nor a swipe");
    }

    [Test]
    public void Move_When_DraggedVerticallyBeforeTheHoldActionRan_Then_TheContactShouldBeLeftToOthers()
    {
        var recognizer = new ContactRecognizer(Options);
        recognizer.Press(Origin, Start, canSwipeForMenu: true, ContactHold.Action, SwipeActions.None, RowWidth);

        recognizer.Move(At(2, 30)).Should().Be(ContactChange.Yielded);

        recognizer.TryHold(Start + Options.HoldDuration).Should().Be(ContactHold.None, "a list that pans is not held");
    }

    [Test]
    public void Release_When_HelpWasShown_Then_ItShouldNotBeATap()
    {
        var recognizer = Pressed();
        recognizer.TryHold(Start + Options.HoldDuration);

        var release = recognizer.Release(Origin);

        release.Should().Be(ContactRelease.HelpReleased);
    }

    [Test]
    public void TryHold_When_TheContactMovedPastTheSlop_Then_HelpShouldNotBegin()
    {
        var recognizer = Pressed();
        recognizer.Move(At(5, 30));

        var held = recognizer.TryHold(Start + Options.HoldDuration);

        held.Should().Be(ContactHold.None);
        recognizer.HoldDeadline.Should().BeNull();
    }

    [Test]
    public void TryHold_When_TheElementHasNoTooltip_Then_HelpShouldNotBegin()
    {
        var recognizer = new ContactRecognizer(Options);
        recognizer.Press(Origin, Start, canSwipeForMenu: true, canHelp: false);

        var held = recognizer.TryHold(Start + Options.HoldDuration);

        held.Should().Be(ContactHold.None);
        recognizer.Release(Origin).Should().Be(ContactRelease.Tap);
    }

    [Test]
    public void Move_When_SwipingSidewaysWhileHelpIsShown_Then_TheHoldShouldTurnIntoASwipe()
    {
        var recognizer = Pressed();
        recognizer.TryHold(Start + Options.HoldDuration);

        recognizer.Move(At(20, 0)).Should().Be(ContactChange.SwipeStarted);
        recognizer.Move(At(Options.SwipeDistance + 5, 0));
        var release = recognizer.Release(At(Options.SwipeDistance + 5, 0));

        release.Should().Be(ContactRelease.ContextMenu);
    }

    [Test]
    public void Move_When_DraggingVerticallyWhileHelpIsShown_Then_HelpShouldStay()
    {
        var recognizer = Pressed();
        recognizer.TryHold(Start + Options.HoldDuration);

        var change = recognizer.Move(At(0, 30));

        change.Should().Be(ContactChange.None);
        recognizer.State.Should().Be(ContactState.Helping);
    }

    [Test]
    public void PeekOffset_When_SwipedBeyondTheSwipeDistance_Then_TheElementShouldResistFollowing()
    {
        var recognizer = Pressed();
        recognizer.Move(At(-(Options.SwipeDistance / 2), 0));
        recognizer.PeekOffset.Should().Be(-(Options.SwipeDistance / 2));
        recognizer.Progress.Should().Be(0.5);

        recognizer.Move(At(-(Options.SwipeDistance + 100), 0));

        recognizer.PeekOffset.Should().Be(-(Options.SwipeDistance + (100 * Options.OvershootFactor)));
        recognizer.Progress.Should().Be(1);
    }

    [Test]
    public void Cancel_When_Swiping_Then_TheElementShouldStopFollowing()
    {
        var recognizer = Pressed();
        recognizer.Move(At(Options.SwipeDistance, 0));

        recognizer.Cancel();

        recognizer.State.Should().Be(ContactState.Idle);
        recognizer.PeekOffset.Should().Be(0);
        recognizer.Release(At(Options.SwipeDistance, 0)).Should().Be(ContactRelease.None);
    }

    [Test]
    public void Release_When_SwipedPastTheActionDistanceTowardsAnAction_Then_ItShouldRunTheAction()
    {
        var recognizer = PressedWithActions(SwipeActions.Left, RowWidth);
        recognizer.Move(At(-(RowWidth / 2) - 10, 0));

        recognizer.IsActionArmed.Should().BeTrue();
        recognizer.IsArmed.Should().BeFalse("releasing now runs the action rather than opening the menu");
        recognizer.Release(At(-(RowWidth / 2) - 10, 0)).Should().Be(ContactRelease.SwipeAction);
        recognizer.Direction.Should().Be(SwipeDirection.Left);
    }

    [Test]
    public void Release_When_SwipedLongTheWayThatHasNoAction_Then_ItShouldOpenTheMenu()
    {
        var recognizer = PressedWithActions(SwipeActions.Left, RowWidth);
        recognizer.Move(At((RowWidth / 2) + 10, 0));

        recognizer.IsActionArmed.Should().BeFalse();
        recognizer.Release(At((RowWidth / 2) + 10, 0)).Should().Be(ContactRelease.ContextMenu);
    }

    [Test]
    public void PeekOffset_When_SwipedIntoTheDetent_Then_TheElementShouldResistAndReleasingShouldOpenTheMenu()
    {
        var recognizer = PressedWithActions(SwipeActions.Left, RowWidth);
        var detentEnd = Options.SwipeDistance + Options.SwipeActionDetent;
        recognizer.Move(At(-detentEnd, 0));

        recognizer.PeekOffset.Should().Be(-(Options.SwipeDistance + (Options.SwipeActionDetent * Options.OvershootFactor)));
        recognizer.ActionProgress.Should().Be(0);
        recognizer.Release(At(-detentEnd, 0)).Should().Be(ContactRelease.ContextMenu);
    }

    [Test]
    public void PeekOffset_When_SwipedPastTheDetentTowardsAnAction_Then_TheElementShouldFollowAgain()
    {
        var recognizer = PressedWithActions(SwipeActions.Right, RowWidth);
        var detentEnd = Options.SwipeDistance + Options.SwipeActionDetent;
        recognizer.Move(At(detentEnd + 50, 0));

        recognizer.PeekOffset.Should().Be(Options.SwipeDistance + (Options.SwipeActionDetent * Options.OvershootFactor) + 50);
        recognizer.ActionProgress.Should().BeApproximately(50 / ((RowWidth / 2) - detentEnd), 1e-9);
        recognizer.IsArmed.Should().BeTrue("until the action distance, releasing still opens the menu");
    }

    [Test]
    public void Release_When_TheElementIsNarrow_Then_TheActionShouldStillBeBeyondTheMenuAndTheDetent()
    {
        var recognizer = PressedWithActions(SwipeActions.Left, 100);
        var shortest = (Options.SwipeDistance * 2) + Options.SwipeActionDetent;
        recognizer.Move(At(-(shortest - 1), 0));
        recognizer.IsActionArmed.Should().BeFalse();

        recognizer.Move(At(-shortest, 0));

        recognizer.Release(At(-shortest, 0)).Should().Be(ContactRelease.SwipeAction);
    }

    [Test]
    public void Release_When_TheElementIsWide_Then_TheActionShouldRunAtTheMaximumDistance()
    {
        var recognizer = PressedWithActions(SwipeActions.Left, 1200);
        recognizer.Move(At(-(Options.SwipeActionMaxDistance - 1), 0));
        recognizer.IsActionArmed.Should().BeFalse();

        recognizer.Move(At(-Options.SwipeActionMaxDistance, 0));

        recognizer.Release(At(-Options.SwipeActionMaxDistance, 0)).Should().Be(ContactRelease.SwipeAction);
    }

    [Test]
    public void Release_When_TheMenuIsLeftToTheLongPressAndTheSwipeIsShort_Then_NothingShouldBeAskedFor()
    {
        var recognizer = PressedWithActions(SwipeActions.Left, RowWidth, canSwipeForMenu: false);

        recognizer.Move(At(-12, 0)).Should().Be(ContactChange.SwipeStarted);
        recognizer.Move(At(-(Options.SwipeDistance + 10), 0));

        recognizer.IsArmed.Should().BeFalse("a swipe asks for no menu where the long press opens it");
        recognizer.Release(At(-(Options.SwipeDistance + 10), 0)).Should().Be(ContactRelease.SwipeCanceled);
    }

    [Test]
    public void Release_When_TheMenuIsLeftToTheLongPressAndTheSwipeReachesTheAction_Then_ItShouldRunTheAction()
    {
        var recognizer = PressedWithActions(SwipeActions.Left, RowWidth, canSwipeForMenu: false);
        recognizer.Move(At(-12, 0));

        recognizer.Move(At(-RowWidth / 2, 0));

        recognizer.IsActionArmed.Should().BeTrue();
        recognizer.Release(At(-RowWidth / 2, 0)).Should().Be(ContactRelease.SwipeAction);
    }

    [Test]
    public void PeekOffset_When_TheMenuIsLeftToTheLongPress_Then_TheElementShouldFollowTowardsTheActionWithoutADetent()
    {
        var recognizer = PressedWithActions(SwipeActions.Left, RowWidth, canSwipeForMenu: false);
        recognizer.Move(At(-12, 0));
        var offset = -(Options.SwipeDistance + (Options.SwipeActionDetent / 2));

        recognizer.Move(At(offset, 0));

        recognizer.PeekOffset.Should().Be(offset);
    }

    [Test]
    public void PeekOffset_When_TheMenuIsLeftToTheLongPressAndSwipedTheWayWithoutAnAction_Then_TheElementShouldOnlyGiveALittle()
    {
        var recognizer = PressedWithActions(SwipeActions.Left, RowWidth, canSwipeForMenu: false);
        recognizer.Move(At(12, 0));

        recognizer.Move(At(Options.SwipeDistance, 0));

        recognizer.PeekOffset.Should().BeApproximately(Options.SwipeDistance * Options.OvershootFactor, 1e-9);
        recognizer.Release(At(Options.SwipeDistance, 0)).Should().Be(ContactRelease.SwipeCanceled);
    }

    [Test]
    public void Press_When_TheMenuIsLeftToTheLongPressAndThereIsNoActionNorTooltip_Then_TheContactShouldBeLeftToOthers()
    {
        var recognizer = new ContactRecognizer(Options);

        recognizer.Press(Origin, Start, canSwipeForMenu: false, ContactHold.None, SwipeActions.None, RowWidth);

        recognizer.State.Should().Be(ContactState.Yielded);
    }

    private static ContactRecognizer PressedWithActions(SwipeActions actions, double width, bool canSwipeForMenu = true)
    {
        var recognizer = new ContactRecognizer(Options);
        recognizer.Press(Origin, Start, canSwipeForMenu, ContactHold.Help, actions, width);
        return recognizer;
    }

    private static ContactRecognizer Pressed()
    {
        var recognizer = new ContactRecognizer(Options);
        recognizer.Press(Origin, Start, canSwipeForMenu: true, canHelp: true);
        return recognizer;
    }

    private static ContactPoint At(double deltaX, double deltaY) => new(Origin.X + deltaX, Origin.Y + deltaY);
}
