// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageStackControllerTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls.Primitives.Tests;

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using AwesomeAssertions;
using TUnit.Core;

/// <summary>
/// The page stack's behavior against <see cref="FakePageStackHost"/>, which has a viewport of 500, a padding (and so an
/// inset) of 24 and a spacing of 24.
/// </summary>
/// <remarks>
/// Pages of 400 fit, so page i starts at 424 * i. With a page of 1200 second, <see cref="Tall"/>, page 1 is
/// oversized with the zone [424, 1172], and pages 2 and 3 start at 1648 and 2072. With a page of 1200 last,
/// <see cref="TallLast"/>, page 2 has the zone [848, 1596].
/// </remarks>
public class PageStackControllerTests
{
    private const double PageStart = 424;

    private static readonly double[] Tall = [400, 1200, 400, 400];

    private static readonly double[] TallLast = [400, 400, 1200];

    [Test]
    public void ResetItems_When_TheActiveIndexWasSetBeforeThePages_Then_TheStackShouldLandOnThatPage()
    {
        // The scroll viewer only learns the extent after the first layout, so the first jump is clamped to 0 and has
        // to be applied again once it reports the new extent.
        var host = FakePageStackHost.CreateUniform(5, activeIndex: 3);

        host.CurrentOffset.Should().Be(3 * PageStart);
        host.Controller.ActiveIndex.Should().Be(3);
        host.Controller.IsScrollAnimating.Should().BeFalse();
        host.ScrollCalls.Should().Contain((3 * PageStart, 0d));
    }

    [Test]
    public void ResetItems_When_ThePagesAreFirstLaidOut_Then_OnlyNearbyPagesShouldBeRealized()
    {
        var host = FakePageStackHost.CreateUniform(9, realizationRadius: 1);

        host.Controller.ActiveIndex.Should().Be(0);
        host.Realized.Should().Equal(0, 1);
    }

    [Test]
    public void OnWheel_When_OneNotchDown_Then_TheStackShouldAnimateToTheNextPageAndFinishExactlyThere()
    {
        var host = FakePageStackHost.CreateUniform(5);

        var result = host.Controller.OnWheel(-1, 1000, NestedScroll.None);

        result.Should().Be(WheelResult.Handled);
        host.Controller.IsScrollAnimating.Should().BeTrue();
        host.Controller.ActiveIndex.Should().Be(1);
        host.CurrentOffset.Should().Be(0);
        host.IsFrameRequested.Should().BeTrue();

        var frames = host.RunFrames();

        var offsets = frames.Select(x => x.Offset).ToArray();
        for (var i = 1; i < offsets.Length; i++)
        {
            offsets[i].Should().BeGreaterThanOrEqualTo(offsets[i - 1]);
        }

        offsets[^1].Should().Be(PageStart);
        offsets[^2].Should().BeLessThan(PageStart);

        // The animation is timed from its first frame and lasts between the shortest and the longest duration.
        var duration = frames[^1].Time - frames[0].Time;
        duration.Should().BeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(180));
        duration.Should().BeLessThan(TimeSpan.FromMilliseconds(380) + FakePageStackHost.FrameInterval);
        host.Controller.IsScrollAnimating.Should().BeFalse();
        host.ActiveIndexChanges.Should().Equal(1);
    }

    [Test]
    public void OnScrollChanged_When_TheControllersOwnFramesAreReported_Then_TheyShouldNotCountAsFreeScrolling()
    {
        var host = FakePageStackHost.CreateUniform(5);
        host.ReportsOwnScrolls.Should().BeTrue();

        host.Controller.OnWheel(-1, 1000, NestedScroll.None);
        while (host.IsFrameRequested)
        {
            host.Controller.IsScrollAnimating.Should().BeTrue();
            host.RunFrame();
        }

        // The last frame's offset is reported on the next layout pass.
        host.Arrange();

        host.OwnScrollReports.Should().BeGreaterThan(2);
        host.SettleTimerStarts.Should().Be(0);
        host.Controller.IsFreeScrolling.Should().BeFalse();
        host.Controller.IsScrollAnimating.Should().BeFalse();
        host.CurrentOffset.Should().Be(PageStart);
        host.Controller.ActiveIndex.Should().Be(1);
    }

    [Test]
    public void AnimateTo_When_TheHostCannotPromiseAFrame_Then_TheStackShouldJumpInsteadOfWaitingForever()
    {
        // CanAnimate said yes, but RequestFrame cannot deliver: a host whose two checks disagree must not hang the
        // stack in an animation that no frame will ever advance.
        var host = FakePageStackHost.CreateUniform(5);
        host.FramesCome = false;

        host.Controller.OnWheel(-1, 1000, NestedScroll.None);

        host.Controller.IsScrollAnimating.Should().BeFalse();
        host.CurrentOffset.Should().Be(PageStart);
        host.Controller.ActiveIndex.Should().Be(1);
    }

    [Test]
    public void OnWheel_When_OneNotchUpOnTheFirstPage_Then_NothingShouldMove()
    {
        var host = FakePageStackHost.CreateUniform(5);

        host.Controller.OnWheel(1, 1000, NestedScroll.None).Should().Be(WheelResult.Handled);

        host.IsFrameRequested.Should().BeFalse();
        host.Controller.IsScrollAnimating.Should().BeFalse();
        host.CurrentOffset.Should().Be(0);
    }

    [Test]
    public void OnWheel_When_MoreNotchesArriveDuringTheAnimation_Then_TheStackShouldGlideOnToThePageTheyAddUpTo()
    {
        var host = FakePageStackHost.CreateUniform(5);

        host.Controller.OnWheel(-1, 1000, NestedScroll.None);
        host.RunFrame();
        host.RunFrame();
        var midway = host.CurrentOffset;
        host.Controller.OnWheel(-1, 1050, NestedScroll.None);
        host.Controller.OnWheel(-1, 1100, NestedScroll.None);
        var frames = host.RunFrames();

        // Each notch steps on from where the running animation is heading, and the view never jumps back.
        midway.Should().BeGreaterThan(0);
        frames.Select(x => x.Offset).Should().OnlyContain(x => x >= midway);
        host.CurrentOffset.Should().Be(3 * PageStart);
        host.Controller.ActiveIndex.Should().Be(3);
    }

    [Test]
    public void OnWheel_When_OneEventCarriesSeveralNotches_Then_TheStackShouldMoveAPagePerNotch()
    {
        var host = FakePageStackHost.CreateUniform(5);

        host.Controller.OnWheel(-3, 1000, NestedScroll.None);
        host.RunFrames();

        host.CurrentOffset.Should().Be(3 * PageStart);
    }

    [Test]
    public void OnWheel_When_TheNextPageIsTallerThanTheViewport_Then_ItShouldBeScrolledThroughBeforeTheFollowingPage()
    {
        var host = FakePageStackHost.Create(Tall, activeIndex: 1);
        var offsets = new List<double>();

        for (var i = 0; i < 6; i++)
        {
            host.Controller.OnWheel(-1, 1000 + ((ulong)i * 1000), NestedScroll.None);
            host.RunFrames();
            offsets.Add(host.CurrentOffset);
        }

        // WheelNotchStep at a time, then the end of the page so that its bottom is seen, then the next page.
        offsets.Should().Equal(584, 744, 904, 1064, 1172, 1648);
        PageStackController.WheelNotchStep.Should().Be(160);
        host.Controller.ActiveIndex.Should().Be(2);
    }

    [Test]
    public void OnWheel_When_SteppingUpIntoATallPage_Then_ItsEndShouldBeShownFirst()
    {
        var host = FakePageStackHost.Create(Tall, activeIndex: 2);

        host.Controller.OnWheel(1, 1000, NestedScroll.None);
        host.RunFrames();

        host.CurrentOffset.Should().Be(1172);
        host.Controller.ActiveIndex.Should().Be(1);
    }

    [Test]
    public void OnKey_When_PageDownAndUpInATallPage_Then_TheyShouldMove85PercentOfTheViewport()
    {
        var host = FakePageStackHost.Create(Tall, activeIndex: 1);

        host.Controller.OnKey(PageStackKey.PageDown).Should().BeTrue();
        host.RunFrames();
        var down = host.CurrentOffset;
        host.Controller.OnKey(PageStackKey.PageDown);
        host.RunFrames();
        var end = host.CurrentOffset;
        host.Controller.OnKey(PageStackKey.PageDown);
        host.RunFrames();
        var next = host.CurrentOffset;

        down.Should().Be(PageStart + (500 * PageStackController.PageStepFraction));
        end.Should().Be(1172);
        next.Should().Be(1648);

        host.Controller.OnKey(PageStackKey.PageUp);
        host.RunFrames();
        host.CurrentOffset.Should().Be(1172);
        host.Controller.OnKey(PageStackKey.PageUp);
        host.RunFrames();
        host.CurrentOffset.Should().Be(1172 - (500 * PageStackController.PageStepFraction));
    }

    [Test]
    public void OnKey_When_PageDownOnPagesThatFit_Then_TheStackShouldMoveOnePage()
    {
        var host = FakePageStackHost.CreateUniform(5);

        host.Controller.OnKey(PageStackKey.PageDown);
        host.RunFrames();

        host.CurrentOffset.Should().Be(PageStart);
    }

    [Test]
    [Arguments(PageStackKey.Down, PageStart + PageStackController.ArrowStep)]
    [Arguments(PageStackKey.Up, 0d)]
    public void OnKey_When_AnArrowKeyInATallPage_Then_TheStackShouldMoveAnArrowStepOrToTheNeighbor(PageStackKey key, double expected)
    {
        var host = FakePageStackHost.Create(Tall, activeIndex: 1);

        host.Controller.OnKey(key);
        host.RunFrames();

        host.CurrentOffset.Should().Be(expected);
    }

    [Test]
    public void OnKey_When_HomeAndEnd_Then_TheStackShouldGoToTheFirstPageAndTheEndOfATallLastPage()
    {
        var host = FakePageStackHost.Create(TallLast);

        host.Controller.OnKey(PageStackKey.End).Should().BeTrue();
        host.RunFrames();
        var end = host.CurrentOffset;
        var endIndex = host.Controller.ActiveIndex;
        host.Controller.OnKey(PageStackKey.Home).Should().BeTrue();
        host.RunFrames();

        end.Should().Be(1596);
        endIndex.Should().Be(2);
        host.CurrentOffset.Should().Be(0);
        host.Controller.ActiveIndex.Should().Be(0);
    }

    [Test]
    public void OnKey_When_ThereIsNoLayoutYet_Then_TheKeyShouldNotBeHandled()
    {
        var host = new FakePageStackHost();

        host.Controller.OnKey(PageStackKey.PageDown).Should().BeFalse();
        host.Controller.OnWheel(-1, 1000, NestedScroll.None).Should().Be(WheelResult.NotHandled);
    }

    [Test]
    public void OnWheel_When_ATouchpadSwipes_Then_TheStackShouldStepOnePageAndItsInertiaShouldNotStepAgain()
    {
        var host = FakePageStackHost.CreateUniform(5);

        // The fingers, then the inertia the touchpad driver adds after they lift, with no pause between events.
        host.Controller.OnWheel(-0.3, 1000, NestedScroll.None).Should().Be(WheelResult.Handled);
        host.Controller.OnWheel(-0.3, 1016, NestedScroll.None);
        host.Controller.ActiveIndex.Should().Be(1);
        host.Controller.OnWheel(-0.4, 1032, NestedScroll.None);
        host.Controller.OnWheel(-0.2, 1048, NestedScroll.None);
        host.Controller.OnWheel(-0.1, 1064, NestedScroll.None);
        host.RunFrames();

        host.CurrentOffset.Should().Be(PageStart);

        // A pause starts a new swipe.
        host.Controller.OnWheel(-0.3, 2000, NestedScroll.None);
        host.Controller.OnWheel(-0.3, 2016, NestedScroll.None);
        host.RunFrames();

        host.CurrentOffset.Should().Be(2 * PageStart);
    }

    [Test]
    public void OnWheel_When_ATouchpadSwipesInATallPage_Then_TheViewShouldFollowTheFingers()
    {
        var host = FakePageStackHost.Create(Tall, activeIndex: 1);

        host.Controller.OnWheel(-0.5, 1000, NestedScroll.None);

        // Touchpad deltas are already smooth: no animation.
        host.Controller.IsScrollAnimating.Should().BeFalse();
        host.CurrentOffset.Should().Be(PageStart + (0.5 * PageStackController.PrecisePixelsPerNotch));
    }

    [Test]
    public void OnWheel_When_ANestedScrollerCanScroll_Then_TheWheelShouldBeLeftToIt()
    {
        var host = FakePageStackHost.CreateUniform(5);
        var calls = host.ScrollCalls.Count;

        host.Controller.OnWheel(-1, 1000, NestedScroll.CanScroll).Should().Be(WheelResult.NotHandled);

        host.IsFrameRequested.Should().BeFalse();
        host.ScrollCalls.Count.Should().Be(calls);
        host.CurrentOffset.Should().Be(0);
    }

    [Test]
    public void OnWheel_When_ANestedScrollerIsAtItsLimit_Then_NothingShouldMove()
    {
        var host = FakePageStackHost.CreateUniform(5);
        var calls = host.ScrollCalls.Count;

        host.Controller.OnWheel(-1, 1000, NestedScroll.AtLimit).Should().Be(WheelResult.BlockedAtNestedLimit);
        host.Controller.OnWheel(-0.3, 2000, NestedScroll.AtLimit).Should().Be(WheelResult.BlockedAtNestedLimit);

        host.IsFrameRequested.Should().BeFalse();
        host.Controller.IsScrollAnimating.Should().BeFalse();
        host.ScrollCalls.Count.Should().Be(calls);
        host.CurrentOffset.Should().Be(0);
    }

    [Test]
    public void OnWheel_When_ATouchpadSwipeScrolledANestedScroller_Then_ItShouldNotAlsoTurnThePage()
    {
        var host = FakePageStackHost.CreateUniform(5);

        host.Controller.OnWheel(-0.3, 1000, NestedScroll.CanScroll);

        // The nested scroller reached its end in the middle of the swipe; turning the page takes a new swipe.
        host.Controller.OnWheel(-0.4, 1016, NestedScroll.None);
        host.Controller.OnWheel(-0.4, 1032, NestedScroll.None);

        host.IsFrameRequested.Should().BeFalse();
        host.CurrentOffset.Should().Be(0);
    }

    [Test]
    public void OnSettleTimerElapsed_When_ASmallFreeScrollStopsBetweenPages_Then_TheStackShouldMoveOnInItsDirection()
    {
        var host = FakePageStackHost.CreateUniform(5, activeIndex: 1);

        host.UserScrollTo(600);

        host.IsSettleTimerRunning.Should().BeTrue();
        host.FireSettleTimer();
        host.RunFrames();

        // 600 is nearer page 1 at 424, but a small scroll means the user wanted to go on, so it does not spring back.
        host.CurrentOffset.Should().Be(2 * PageStart);
        host.Controller.ActiveIndex.Should().Be(2);
    }

    [Test]
    public void OnSettleTimerElapsed_When_ALargeFreeScrollStopsBetweenPages_Then_TheStackShouldSettleOnTheNearestPage()
    {
        var host = FakePageStackHost.CreateUniform(5);

        host.UserScrollTo(600);
        host.FireSettleTimer();
        host.RunFrames();

        host.CurrentOffset.Should().Be(PageStart);
        host.Controller.ActiveIndex.Should().Be(1);
    }

    [Test]
    public void OnSettleTimerElapsed_When_AFreeScrollStopsInsideATallPage_Then_TheStackShouldStayThere()
    {
        var host = FakePageStackHost.Create(Tall, activeIndex: 1);

        host.UserScrollTo(700);
        host.FireSettleTimer();

        host.IsFrameRequested.Should().BeFalse();
        host.CurrentOffset.Should().Be(700);
        host.Controller.ActiveIndex.Should().Be(1);
    }

    [Test]
    public void OnThumbDragCompleted_When_TheThumbWasDraggedBetweenPages_Then_SettlingShouldWaitUntilItIsReleased()
    {
        var host = FakePageStackHost.CreateUniform(5, activeIndex: 1);

        host.Controller.OnThumbDragStarted();
        host.UserScrollTo(550);
        host.Controller.IsFreeScrolling.Should().BeTrue();

        // A pause while the thumb is held is not the end of the drag.
        host.IsSettleTimerRunning.Should().BeTrue();
        host.FireSettleTimer();

        host.IsFrameRequested.Should().BeFalse();
        host.CurrentOffset.Should().Be(550);

        host.Controller.OnThumbDragCompleted();
        host.RunFrames();

        // After a drag the nearest page wins, whatever the direction: a small drag down from page 1 springs back to
        // it, where a pause in other free scrolling would have moved on to page 2.
        host.CurrentOffset.Should().Be(PageStart);
        host.Controller.ActiveIndex.Should().Be(1);
        host.Controller.IsFreeScrolling.Should().BeFalse();
    }

    [Test]
    public void OnGestureEnded_When_ATouchPanEndsBetweenPages_Then_TheStackShouldSettleOnTheNearestPage()
    {
        var host = FakePageStackHost.CreateUniform(5, activeIndex: 1);

        host.Controller.OnGestureStarted();
        host.UserScrollTo(550);
        host.Controller.OnGestureEnded();
        host.RunFrames();

        // A small pan down springs back: moving on in its direction would have gone to page 2.
        host.CurrentOffset.Should().Be(PageStart);
        host.Controller.ActiveIndex.Should().Be(1);
    }

    [Test]
    public void ChangeItems_When_APageIsInsertedAboveTheVisiblePage_Then_ThatPageShouldStayInView()
    {
        var host = FakePageStackHost.CreateUniform(5, activeIndex: 2);
        var items = host.Items.ToList();
        items.Insert(0, "new");

        host.ChangeItems(items, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, new object[] { "new" }, 0));

        host.CurrentOffset.Should().Be(3 * PageStart);
        host.Controller.ActiveIndex.Should().Be(3);
        host.Items[host.Controller.ActiveIndex].Should().Be("p2");
        host.Controller.IsScrollAnimating.Should().BeFalse();
    }

    [Test]
    public void ChangeItems_When_TheActivePageIsRemoved_Then_TheStackShouldFollowToThePageThatTakesItsPlace()
    {
        var host = FakePageStackHost.CreateUniform(5, activeIndex: 2);
        var items = host.Items.Where(x => !Equals(x, "p2")).ToList();

        host.ChangeItems(items, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, new object[] { "p2" }, 2));

        host.Controller.ActiveIndex.Should().Be(2);
        host.Items[2].Should().Be("p3");
        host.CurrentOffset.Should().Be(2 * PageStart);
    }

    [Test]
    public void ChangeItems_When_TheLastPageIsRemovedWhileOnIt_Then_TheStackShouldFollowToThePageBefore()
    {
        var host = FakePageStackHost.CreateUniform(5, activeIndex: 4);
        var items = host.Items.Take(4).ToList();

        host.ChangeItems(items, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, new object[] { "p4" }, 4));

        host.Controller.ActiveIndex.Should().Be(3);
        host.CurrentOffset.Should().Be(3 * PageStart);
    }

    [Test]
    public void ChangeItems_When_APageIsAddedDuringAnAnimation_Then_TheAnimationShouldStillEndOnItsPage()
    {
        var host = FakePageStackHost.CreateUniform(5);
        host.Controller.OnWheel(-1, 1000, NestedScroll.None);
        host.RunFrame();
        host.RunFrame();
        var items = host.Items.ToList();
        items.Add("new");

        host.ChangeItems(items, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, new object[] { "new" }, 5));
        host.RunFrames();

        host.CurrentOffset.Should().Be(PageStart);
        host.Controller.ActiveIndex.Should().Be(1);
    }

    [Test]
    public void ChangeItems_When_APageIsInsertedAboveTheLastPage_Then_TheOffsetTheScrollViewerClampedShouldBeAppliedOnceItsExtentCatchesUp()
    {
        var host = FakePageStackHost.CreateUniform(5, activeIndex: 4);
        var items = host.Items.ToList();
        items.Insert(0, "new");

        host.ChangeItems(items, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, new object[] { "new" }, 0));

        // The panel is arranged before the scroll viewer learns the taller extent: it clamps the new offset to the old
        // largest offset, and the controller applies it again when the scroll viewer reports the new extent.
        host.ScrollCalls.Should().Contain((5 * PageStart, 4 * PageStart));
        host.CurrentOffset.Should().Be(5 * PageStart);
        host.Controller.ActiveIndex.Should().Be(5);
    }

    [Test]
    public void OnPanelArranged_When_APageAboveTheViewportTurnsOutTaller_Then_TheVisiblePageShouldStayInPlace()
    {
        var host = FakePageStackHost.CreateUniform(5, activeIndex: 3);

        host.SetPageHeight("p1", 600);
        host.Arrange();

        host.CurrentOffset.Should().Be(host.Tops[3] - host.Inset);
        host.CurrentOffset.Should().Be((3 * PageStart) + 200);
        host.Controller.ActiveIndex.Should().Be(3);
    }

    [Test]
    public void OnPanelArranged_When_APageAboveTurnsOutTallerDuringAnAnimation_Then_TheAnimationShouldEndOnItsPage()
    {
        var host = FakePageStackHost.CreateUniform(5, activeIndex: 1);
        host.Controller.OnWheel(-1, 1000, NestedScroll.None);
        host.RunFrame();
        host.RunFrame();

        host.SetPageHeight("p0", 600);
        host.Arrange();
        host.RunFrames();

        host.CurrentOffset.Should().Be(host.Tops[2] - host.Inset);
        host.Controller.ActiveIndex.Should().Be(2);
    }

    [Test]
    public void OnScrollChanged_When_TheViewportGrowsOnTheLastPage_Then_TheOffsetTheScrollViewerClampedShouldBeUndone()
    {
        var host = FakePageStackHost.CreateUniform(5, activeIndex: 4);

        // The scroll viewer takes the taller viewport before the taller extent, and clamps 1696 to 2196 - 700 = 1496
        // in between. That is not the user scrolling: the last page is put back once the extent catches up.
        host.ResizeViewport(700);

        host.CurrentOffset.Should().Be(4 * PageStart);
        host.Controller.ActiveIndex.Should().Be(4);
        host.IsSettleTimerRunning.Should().BeFalse();
        host.Controller.IsScrollAnimating.Should().BeFalse();
    }

    [Test]
    public void OnDetached_When_AnAnimationIsRunning_Then_ItShouldFinishAtItsTarget()
    {
        var host = FakePageStackHost.CreateUniform(5);
        host.Controller.OnWheel(-1, 1000, NestedScroll.None);
        host.RunFrame();
        host.RunFrame();
        host.CurrentOffset.Should().BeLessThan(PageStart);

        host.Controller.OnDetached();

        host.CurrentOffset.Should().Be(PageStart);
        host.Controller.IsScrollAnimating.Should().BeFalse();
        host.Controller.ActiveIndex.Should().Be(1);
    }

    [Test]
    public void OnDetached_When_TheSettleTimerIsRunning_Then_ItShouldBeStoppedAndTheViewLeftAlone()
    {
        var host = FakePageStackHost.CreateUniform(5);
        host.UserScrollTo(600);
        host.IsSettleTimerRunning.Should().BeTrue();

        host.Controller.OnDetached();

        // No timer may fire into a control that is not shown; SettleNow brings it to rest when it is shown again.
        host.IsSettleTimerRunning.Should().BeFalse();
        host.IsFrameRequested.Should().BeFalse();
        host.CurrentOffset.Should().Be(600);
    }

    [Test]
    public void OnScrollBarStep_When_AnArrowWasClicked_Then_TheViewShouldBePutBackAndStepped()
    {
        var host = FakePageStackHost.CreateUniform(5);

        host.ScrollBarMovesTo(16);
        host.Controller.OnScrollBarStep(+1, large: false);

        // The scrollbar's own small change is undone before the animation starts, so that it starts where the
        // stack was.
        host.CurrentOffset.Should().Be(0);
        host.Controller.IsScrollAnimating.Should().BeTrue();

        // The scroll viewer reports its change late; that is not the user scrolling freely.
        host.ReportScrollChanged();
        host.Controller.IsScrollAnimating.Should().BeTrue();
        host.IsSettleTimerRunning.Should().BeFalse();

        var frames = host.RunFrames();

        frames.Select(x => x.Offset).Should().OnlyContain(x => x >= 0);
        host.CurrentOffset.Should().Be(PageStart);
    }

    [Test]
    public void OnScrollBarStep_When_TheScrollChangeIsReportedFirst_Then_TheViewShouldStillStepFromWhereTheStackWas()
    {
        var host = FakePageStackHost.Create(Tall, activeIndex: 1);

        // A platform may report the scrollbar's own change before its step event: the step must still start where
        // the stack was, at 424, not at the 504 the scrollbar moved to.
        host.UserScrollTo(504);
        host.Controller.OnScrollBarStep(+1, large: false);
        host.RunFrames();

        host.CurrentOffset.Should().Be(PageStart + PageStackController.ArrowStep);
    }

    [Test]
    public void OnScrollBarStep_When_AnEarlierFreeScrollWasOverruledByAStep_Then_TheViewShouldNotJumpBackToWhereThatScrollStarted()
    {
        var host = FakePageStackHost.CreateUniform(8, activeIndex: 1);
        var start = host.CurrentOffset;

        // A scroll the stack did not make (Ctrl+wheel say), overruled at once by Page Down, then two pages on.
        host.UserScrollTo(start + 48);
        host.Controller.OnKey(PageStackKey.PageDown);
        host.RunFrames();
        host.Controller.OnKey(PageStackKey.PageDown);
        host.RunFrames();
        var before = host.CurrentOffset;
        host.Controller.ActiveIndex.Should().Be(3);
        var calls = host.ScrollCalls.Count;

        host.Controller.OnScrollBarStep(+1, large: false);
        host.RunFrames();

        host.ScrollCalls.Skip(calls).Should().OnlyContain(call => call.Requested >= before - PageSnapGeometry.Epsilon);
        host.Controller.ActiveIndex.Should().Be(4);
    }

    [Test]
    public void OnScrollBarStep_When_TheTrackWasClickedInATallPage_Then_TheStackShouldStepPageStepFractionOfTheViewport()
    {
        var host = FakePageStackHost.Create(Tall, activeIndex: 1);

        host.ScrollBarMovesTo(PageStart + 500);
        host.Controller.OnScrollBarStep(+1, large: true);
        host.RunFrames();

        host.CurrentOffset.Should().Be(PageStart + (500 * PageStackController.PageStepFraction));
    }

    [Test]
    public void BringIntoView_When_PartOfATallPageIsBelowTheViewport_Then_TheStackShouldScrollJustEnough()
    {
        var host = FakePageStackHost.Create(Tall, activeIndex: 1);

        host.Controller.BringIntoView(1, 1300, 1340).Should().BeTrue();
        host.RunFrames();

        // The bottom of what to show ends up an inset above the bottom of the viewport.
        host.CurrentOffset.Should().Be(1340 + 24 - 500);
        host.Controller.ActiveIndex.Should().Be(1);
    }

    [Test]
    public void BringIntoView_When_ItIsAlreadyVisible_Then_NothingShouldMove()
    {
        var host = FakePageStackHost.Create(Tall, activeIndex: 1);

        host.Controller.BringIntoView(1, 500, 540).Should().BeTrue();

        host.IsFrameRequested.Should().BeFalse();
        host.CurrentOffset.Should().Be(PageStart);
    }

    [Test]
    public void BringIntoView_When_ItIsOnTheNextPage_Then_TheStackShouldNotLeaveThatPagesZone()
    {
        var host = FakePageStackHost.Create(Tall, activeIndex: 1);

        host.Controller.BringIntoView(2, 1700, 1740).Should().BeTrue();
        host.RunFrames();

        host.CurrentOffset.Should().Be(1648);
        host.Controller.ActiveIndex.Should().Be(2);
    }

    [Test]
    public void BringIntoView_When_ThePageDoesNotExist_Then_ResultShouldBeFalse()
    {
        var host = FakePageStackHost.Create(Tall);

        host.Controller.BringIntoView(9, 0, 10).Should().BeFalse();
        host.Controller.BringIntoView(-1, 0, 10).Should().BeFalse();
    }

    [Test]
    [Arguments(0, new[] { 4, 5 })]
    [Arguments(1, new[] { 3, 4, 5 })]
    [Arguments(3, new[] { 1, 2, 3, 4, 5, 6, 7 })]
    public void UpdateRealization_When_OnAPage_Then_ThePagesWithinTheRadiusAndInTheViewportShouldBeRealized(int radius, int[] expected)
    {
        // The top of page 5 peeks into the viewport below page 4, so it is realized even with no radius.
        var host = FakePageStackHost.CreateUniform(9, realizationRadius: radius);

        host.Controller.ScrollToPage(4, animate: false);

        host.Realized.Should().Equal(expected);
    }

    [Test]
    public void ScrollToPage_When_ThePageIsFarAway_Then_TheStackShouldJumpCloseAndAnimateOnlyTheLastStretch()
    {
        var host = FakePageStackHost.CreateUniform(9);
        var before = host.Realizations.Count;

        host.Controller.ScrollToPage(8);

        host.CurrentOffset.Should().Be((8 * PageStart) - (500 * 0.6));
        host.Controller.ActiveIndex.Should().Be(8);
        host.Realized.Should().Equal(6, 7, 8);
        host.RunFrames();
        host.CurrentOffset.Should().Be(8 * PageStart);
        host.Realized.Should().Equal(6, 7, 8);

        // Pages far from the target are never realized on the way, in any plan applied during the jump or the
        // animation.
        var plans = host.Realizations.Skip(before).ToList();
        plans.Should().NotBeEmpty();
        plans.Should().OnlyContain(plan => !plan.Take(6).Any(x => x));
    }

    [Test]
    public void ScrollToPage_When_TheRadiusIsIntMaxValue_Then_EveryPageShouldBeRealizedAndTheStackShouldAnimateAllTheWay()
    {
        var host = FakePageStackHost.CreateUniform(9, realizationRadius: int.MaxValue);

        host.Controller.ScrollToPage(8);

        // Every page is realized, so there is no need to jump close first.
        host.Realized.Should().Equal(0, 1, 2, 3, 4, 5, 6, 7, 8);
        host.ScrollCalls.Select(call => call.Requested).Should().NotContain((8 * PageStart) - (500 * 0.6));
        host.RunFrames();
        host.CurrentOffset.Should().Be(8 * PageStart);
        host.Realized.Should().Equal(0, 1, 2, 3, 4, 5, 6, 7, 8);
    }

    [Test]
    public void UpdateRealization_When_PagesAreKept_Then_PagesShouldKeepTheirControlsOnceTheyHaveThem()
    {
        var host = FakePageStackHost.CreateUniform(9, realizationRadius: 0);
        host.KeepPagesRealized = true;

        host.Controller.ScrollToPage(4, animate: false);
        host.Controller.ScrollToPage(8, animate: false);

        // Page 1 and page 5 peek into the viewport below pages 0 and 4.
        host.Realized.Should().Equal(0, 1, 4, 5, 8);
    }

    [Test]
    public void UpdateRealization_When_KeepingPagesIsTurnedOff_Then_PagesOutOfReachShouldLoseTheirControls()
    {
        var host = FakePageStackHost.CreateUniform(9, realizationRadius: 0);
        host.KeepPagesRealized = true;
        host.Controller.ScrollToPage(4, animate: false);
        host.Controller.ScrollToPage(8, animate: false);

        host.KeepPagesRealized = false;
        host.Controller.UpdateRealization();

        host.Realized.Should().Equal(8);
    }

    [Test]
    public void ScrollToPage_When_AnimationIsOff_Then_TheStackShouldJumpAtOnce()
    {
        var host = FakePageStackHost.CreateUniform(5);
        host.CanAnimate = false;

        host.Controller.ScrollToPage(3);

        host.IsFrameRequested.Should().BeFalse();
        host.CurrentOffset.Should().Be(3 * PageStart);
        host.Controller.ActiveIndex.Should().Be(3);
    }

    [Test]
    public void OnActiveIndexSet_When_SetFromOutside_Then_TheStackShouldScrollThereAndReportThePageOnce()
    {
        var host = FakePageStackHost.CreateUniform(5);

        host.Controller.OnActiveIndexSet(2);
        host.RunFrames();

        host.CurrentOffset.Should().Be(2 * PageStart);
        host.ActiveIndexChanges.Should().Equal(2);
    }

    [Test]
    [Arguments(1d, false)]
    [Arguments(-1d, false)]
    [Arguments(-2d, false)]
    [Arguments(3d, false)]
    [Arguments(1.005d, false)]
    [Arguments(0.3d, true)]
    [Arguments(-0.5d, true)]
    [Arguments(0.98d, true)]
    [Arguments(1.5d, true)]
    [Arguments(-2.25d, true)]
    public void IsPreciseDelta_When_Given_Then_ResultShouldBeTrueForFractionalDeltas(double notches, bool expected)
    {
        PageStackController.IsPreciseDelta(notches).Should().Be(expected);
    }

    [Test]
    [Arguments(0d, 100d, 200d, 1d, true)]
    [Arguments(0d, 100d, 200d, -1d, false)]
    [Arguments(0d, 200d, 200d, -1d, false)]
    public void EvaluateNestedScroller_When_TheContentFits_Then_ResultShouldBeNone(double offset, double extent, double viewport, double notches, bool chains)
    {
        PageStackController.EvaluateNestedScroller(offset, extent, viewport, notches, chains).Should().Be(NestedScroll.None);
    }

    [Test]
    [Arguments(50d, 1d)]
    [Arguments(50d, -1d)]
    [Arguments(200d, 1d)]
    [Arguments(0d, -1d)]
    public void EvaluateNestedScroller_When_ThereIsRoomInTheWheelsDirection_Then_ResultShouldBeCanScroll(double offset, double notches)
    {
        PageStackController.EvaluateNestedScroller(offset, extent: 300, viewport: 100, notches, chains: false).Should().Be(NestedScroll.CanScroll);
        PageStackController.EvaluateNestedScroller(offset, extent: 300, viewport: 100, notches, chains: true).Should().Be(NestedScroll.CanScroll);
    }

    [Test]
    [Arguments(0d, 1d, true, NestedScroll.None)]
    [Arguments(0d, 1d, false, NestedScroll.AtLimit)]
    [Arguments(200d, -1d, true, NestedScroll.None)]
    [Arguments(200d, -1d, false, NestedScroll.AtLimit)]
    public void EvaluateNestedScroller_When_AtTheEndInTheWheelsDirection_Then_ResultShouldDependOnChaining(double offset, double notches, bool chains, NestedScroll expected)
    {
        // Positive notches scroll up, so the top is the end for them.
        PageStackController.EvaluateNestedScroller(offset, extent: 300, viewport: 100, notches, chains).Should().Be(expected);
    }
}
