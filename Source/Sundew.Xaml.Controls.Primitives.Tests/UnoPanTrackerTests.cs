// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UnoPanTrackerTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls.Primitives.Tests;

using System;
using AwesomeAssertions;
using TUnit.Core;

/// <summary>
/// How the page stack recognizes a touch pan on Uno, which raises no direct manipulation events, from the views its
/// scroll viewer reports and the touch contacts it sees.
/// </summary>
public class UnoPanTrackerTests
{
    private const uint Finger = 7;

    private static readonly TimeSpan Start = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan SettleDelay = PageStackController.SettleDelay;

    [Test]
    public void TryStart_When_AForeignIntermediateViewIsReported_Then_APanShouldStart()
    {
        var tracker = new UnoPanTracker();

        var started = tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start);

        started.Should().BeTrue();
        tracker.IsPanning.Should().BeTrue();
    }

    [Test]
    public void TryStart_When_TheScrollViewerAnimatesAScrollBarClick_Then_NoPanShouldStart()
    {
        var tracker = new UnoPanTracker();
        tracker.OnScrollBarStep(Start);

        var started = tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start + TimeSpan.FromMilliseconds(30));

        started.Should().BeFalse();
        tracker.IsPanning.Should().BeFalse();
    }

    [Test]
    public void TryStart_When_TheScrollBarClickIsLongPast_Then_APanShouldStart()
    {
        var tracker = new UnoPanTracker();
        tracker.OnScrollBarStep(Start);

        var started = tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start + UnoPanTracker.ScrollBarAnimationTime);

        started.Should().BeTrue();
    }

    [Test]
    public void TryStart_When_AFingerTapsAfterAScrollBarClick_Then_NoPanShouldStart()
    {
        var tracker = new UnoPanTracker();
        tracker.OnScrollBarStep(Start);
        tracker.OnContactPressed(Finger);
        tracker.OnContactReleased(Finger);

        tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start + TimeSpan.FromMilliseconds(30)).Should().BeFalse();
    }

    [Test]
    public void TryStart_When_AFingerIsTakenOverForAPanSoonAfterAScrollBarClick_Then_APanShouldStart()
    {
        var tracker = new UnoPanTracker();
        tracker.OnScrollBarStep(Start);
        tracker.OnContactPressed(Finger);
        tracker.OnContactCanceled(Finger);

        var started = tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start + TimeSpan.FromMilliseconds(100));

        started.Should().BeTrue();
    }

    [Test]
    public void TryStart_When_TheThumbIsDragged_Then_NoPanShouldStart()
    {
        var tracker = new UnoPanTracker();

        tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: true, Start).Should().BeFalse();
    }

    [Test]
    public void TryEndOnSettle_When_NoContactIsDown_Then_ThePanShouldEnd()
    {
        var tracker = new UnoPanTracker();
        tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start);

        var ended = tracker.TryEndOnSettle(Start + SettleDelay);

        ended.Should().BeTrue();
        tracker.IsPanning.Should().BeFalse();
    }

    [Test]
    public void TryEndOnSettle_When_AFingerTakenOverByThePanRestsOnTheStack_Then_ThePanShouldGoOn()
    {
        var tracker = new UnoPanTracker();
        tracker.OnContactPressed(Finger);
        tracker.OnContactCanceled(Finger);
        tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start);

        var ended = tracker.TryEndOnSettle(Start + SettleDelay);

        ended.Should().BeFalse();
        tracker.IsPanning.Should().BeTrue();
    }

    [Test]
    public void TryEndOnSettle_When_AFingerRestsOnTheStack_Then_ThePanShouldGoOn()
    {
        var tracker = new UnoPanTracker();
        tracker.OnContactPressed(Finger);
        tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start);

        tracker.TryEndOnSettle(Start + SettleDelay).Should().BeFalse();
    }

    [Test]
    public void TryEndOnSettle_When_AnotherFingerTappedBeforeTheRestingFingerPanned_Then_ThePanShouldGoOn()
    {
        var tracker = new UnoPanTracker();
        tracker.OnContactPressed(Finger);
        tracker.OnContactPressed(Finger + 1);
        tracker.OnContactReleased(Finger + 1);
        tracker.OnContactCanceled(Finger);
        tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start);

        var ended = tracker.TryEndOnSettle(Start + SettleDelay);

        ended.Should().BeFalse();
        tracker.HasContact.Should().BeTrue();
    }

    [Test]
    public void TryEndOnView_When_ThePanEnds_Then_AFingerThatWasNotTakenOverShouldStillBeDown()
    {
        var tracker = new UnoPanTracker();
        tracker.OnContactPressed(Finger);
        tracker.OnContactCanceled(Finger);
        tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start);
        tracker.OnContactPressed(Finger + 1);

        tracker.TryEndOnView(isIntermediate: false, Start + SettleDelay);

        tracker.HasContact.Should().BeTrue();
        tracker.OnContactReleased(Finger + 1);
        tracker.HasContact.Should().BeFalse();
    }

    [Test]
    public void TryEndOnSettle_When_TheFingerIsReleased_Then_ThePanShouldEnd()
    {
        var tracker = new UnoPanTracker();
        tracker.OnContactPressed(Finger);
        tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start);
        tracker.OnContactReleased(Finger);

        tracker.TryEndOnSettle(Start + SettleDelay).Should().BeTrue();
    }

    [Test]
    public void TryEndOnSettle_When_AFingerRestsLongerThanTheScrollViewerCouldTakeToReportTheEnd_Then_ThePanShouldEnd()
    {
        var tracker = new UnoPanTracker();
        tracker.OnContactPressed(Finger);
        tracker.OnContactCanceled(Finger);
        tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start);

        tracker.TryEndOnSettle(Start + UnoPanTracker.MaxContactRest).Should().BeTrue();
    }

    [Test]
    public void TryEndOnSettle_When_TheViewKeepsMoving_Then_TheRestShouldCountFromTheLastView()
    {
        var tracker = new UnoPanTracker();
        tracker.OnContactPressed(Finger);
        tracker.OnContactCanceled(Finger);
        tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start);
        var lastView = Start + UnoPanTracker.MaxContactRest;
        tracker.TryEndOnView(isIntermediate: true, lastView);

        tracker.TryEndOnSettle(lastView + SettleDelay).Should().BeFalse();
    }

    [Test]
    public void TryEndOnView_When_TheFinalViewIsReported_Then_ThePanShouldEndAndTheTakenOverFingerBeForgotten()
    {
        var tracker = new UnoPanTracker();
        tracker.OnContactPressed(Finger);
        tracker.OnContactCanceled(Finger);
        tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start);

        var ended = tracker.TryEndOnView(isIntermediate: false, Start + SettleDelay);

        ended.Should().BeTrue();
        tracker.IsPanning.Should().BeFalse();
        tracker.HasContact.Should().BeFalse();
    }

    [Test]
    public void OnContactPressed_When_AFingerWasTakenOverByAnotherScrollViewer_Then_ItShouldBeForgotten()
    {
        var tracker = new UnoPanTracker();
        tracker.OnContactPressed(Finger);
        tracker.OnContactCanceled(Finger);

        tracker.OnContactPressed(Finger + 1);
        tracker.OnContactReleased(Finger + 1);

        tracker.HasContact.Should().BeFalse();
    }

    [Test]
    public void Reset_When_Panning_Then_ThePanAndTheContactsShouldBeForgotten()
    {
        var tracker = new UnoPanTracker();
        tracker.OnContactPressed(Finger);
        tracker.TryStart(isIntermediate: true, isForeign: true, isThumbDragging: false, Start);

        tracker.Reset();

        tracker.IsPanning.Should().BeFalse();
        tracker.HasContact.Should().BeFalse();
    }
}
