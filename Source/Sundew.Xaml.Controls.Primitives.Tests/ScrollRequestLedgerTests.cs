// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ScrollRequestLedgerTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls.Primitives.Tests;

using System;
using AwesomeAssertions;
using TUnit.Core;

/// <summary>
/// How the WinUI page stack tells its own scrolling from the user's, against a scroll viewer that applies ChangeView
/// asynchronously and rounds what it reports, or, on Uno, may apply it at once.
/// </summary>
public class ScrollRequestLedgerTests
{
    private const double ScrollableHeight = 5000;

    private static readonly TimeSpan Start = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(16);

    [Test]
    public void Current_When_ARequestIsNotReportedYet_Then_TheRequestedOffsetShouldBeCurrent()
    {
        var ledger = CreateLoaded();

        ledger.Request(400, before: 0, after: 0, accepted: true, appliedNow: false, Start);

        ledger.Current(0, Start).Should().Be(400);
        ledger.OutstandingCount.Should().Be(1);
    }

    [Test]
    public void Reconcile_When_TheLatestRequestIsReportedRounded_Then_TheRequestedOffsetShouldBeCurrent()
    {
        var ledger = CreateLoaded();
        ledger.Request(400.3, before: 0, after: 0, accepted: true, appliedNow: false, Start);

        var foreign = ledger.Reconcile(400.5, ScrollableHeight, Start + Frame);

        foreign.Should().BeFalse();
        ledger.OutstandingCount.Should().Be(0);
        ledger.Current(400.5, Start + Frame).Should().Be(400.3);
    }

    [Test]
    public void Current_When_TheScrollViewerMovesOnFromAnAppliedRequest_Then_ItsOffsetShouldBeCurrent()
    {
        var ledger = CreateLoaded();
        ledger.Request(400.3, before: 0, after: 0, accepted: true, appliedNow: false, Start);
        ledger.Reconcile(400.5, ScrollableHeight, Start + Frame);

        ledger.Current(420, Start + Frame).Should().Be(420);
    }

    [Test]
    public void Reconcile_When_AnOlderRequestIsReportedFirst_Then_TheNewerOneShouldStayCurrent()
    {
        var ledger = CreateLoaded();
        ledger.Request(100, before: 0, after: 0, accepted: true, appliedNow: false, Start);
        ledger.Request(200, before: 0, after: 0, accepted: true, appliedNow: false, Start + Frame);
        ledger.Request(300, before: 0, after: 0, accepted: true, appliedNow: false, Start + (2 * Frame));

        var foreign = ledger.Reconcile(200, ScrollableHeight, Start + (2 * Frame));

        foreign.Should().BeFalse();
        ledger.OutstandingCount.Should().Be(1);
        ledger.Current(200, Start + (2 * Frame)).Should().Be(300);
    }

    [Test]
    public void Reconcile_When_TheOffsetMatchesNoRequest_Then_TheChangeShouldBeForeignAndReachableRequestsKept()
    {
        var ledger = CreateLoaded();
        ledger.Request(300, before: 0, after: 0, accepted: true, appliedNow: false, Start);
        ledger.Request(900, before: 0, after: 0, accepted: true, appliedNow: false, Start + Frame);

        var foreign = ledger.Reconcile(50, scrollableHeight: 600, Start + Frame);

        foreign.Should().BeTrue();
        ledger.OutstandingCount.Should().Be(1);
        ledger.Current(50, Start + Frame).Should().Be(300);
    }

    [Test]
    public void Reconcile_When_TheOffsetAlreadyKnownIsReportedLate_Then_TheChangeShouldNotBeForeign()
    {
        var ledger = CreateLoaded();
        ledger.Request(400, before: 0, after: 0, accepted: true, appliedNow: false, Start);
        ledger.Remember(0, Start).Should().Be(400);
        ledger.Reconcile(400, ScrollableHeight, Start + Frame);

        var foreign = ledger.Reconcile(400.4, ScrollableHeight, Start + (2 * Frame));

        foreign.Should().BeFalse();
        ledger.Current(400.4, Start + (2 * Frame)).Should().Be(400);
    }

    [Test]
    public void Current_When_ARequestIsNotReportedWithinItsLifetime_Then_TheScrollViewersOffsetShouldBeCurrent()
    {
        var ledger = CreateLoaded();
        ledger.Request(400, before: 0, after: 0, accepted: true, appliedNow: false, Start);

        var later = Start + ScrollRequestLedger.RequestLifetime + Frame;

        ledger.Current(0, later).Should().Be(0);
        ledger.OutstandingCount.Should().Be(0);
    }

    [Test]
    public void Request_When_AppliedAtOnceWhileAnotherRequestIsOutstanding_Then_TheAppliedOffsetShouldBeCurrent()
    {
        var ledger = CreateLoaded();
        ledger.Request(200, before: 0, after: 0, accepted: true, appliedNow: false, Start);

        ledger.Request(400.2, before: 0, after: 400, accepted: true, appliedNow: true, Start + Frame);
        ledger.Remember(400, Start + Frame);

        ledger.OutstandingCount.Should().Be(0);
        ledger.Current(400, Start + Frame).Should().Be(400.2);

        // Long after any request would have expired, the stack is still where it asked to be.
        ledger.Current(400, Start + TimeSpan.FromSeconds(5)).Should().Be(400.2);
        ledger.Reconcile(400, ScrollableHeight, Start + TimeSpan.FromSeconds(5)).Should().BeFalse();
    }

    [Test]
    public void Request_When_AppliedAtOnceShortOfTheTarget_Then_WhereTheScrollViewerIsShouldBeCurrent()
    {
        var ledger = CreateLoaded();

        ledger.Request(900, before: 0, after: 600, accepted: true, appliedNow: true, Start);

        ledger.OutstandingCount.Should().Be(0);
        ledger.Current(600, Start).Should().Be(600);
    }

    [Test]
    public void Request_When_AlreadyThere_Then_NothingShouldBeWaitedFor()
    {
        var ledger = CreateLoaded();

        ledger.Request(400, before: 400, after: 400, accepted: false, appliedNow: false, Start);
        ledger.Request(400, before: 400, after: 400, accepted: true, appliedNow: false, Start);

        ledger.OutstandingCount.Should().Be(0);
        ledger.Current(400, Start).Should().Be(400);
    }

    [Test]
    public void Request_When_NotAccepted_Then_NothingShouldBeRecorded()
    {
        var ledger = CreateLoaded();

        ledger.Request(400, before: 0, after: 0, accepted: false, appliedNow: false, Start);

        ledger.OutstandingCount.Should().Be(0);
        ledger.Current(0, Start).Should().Be(0);
    }

    [Test]
    public void Request_When_MoreRequestsThanRememberedAreOutstanding_Then_TheOldestShouldBeDropped()
    {
        var ledger = CreateLoaded();

        for (var i = 1; i <= ScrollRequestLedger.MaxOutstandingRequests + 4; i++)
        {
            ledger.Request(i * 10, before: 0, after: 0, accepted: true, appliedNow: false, Start);
        }

        ledger.OutstandingCount.Should().Be(ScrollRequestLedger.MaxOutstandingRequests);
        ledger.Current(0, Start).Should().Be((ScrollRequestLedger.MaxOutstandingRequests + 4) * 10);
    }

    [Test]
    public void Resume_When_APromiseWasMadeOutOfTheTreeLongAgo_Then_ItShouldBeAskedForAgainAndWaitedForFromThen()
    {
        var ledger = CreateLoaded();
        ledger.Suspend();
        ledger.Promise(840, Start);
        var reloaded = Start + TimeSpan.FromSeconds(10);

        ledger.Current(420, reloaded).Should().Be(840);
        var reissued = ledger.Resume(reloaded);

        reissued.Should().Be(840);
        ledger.Current(420, reloaded + ScrollRequestLedger.RequestLifetime - Frame).Should().Be(840);
        ledger.Reconcile(840, ScrollableHeight, reloaded + Frame).Should().BeFalse();
    }

    [Test]
    public void Resume_When_NothingIsOutstanding_Then_NothingShouldBeAskedFor()
    {
        var ledger = CreateLoaded();
        ledger.Suspend();

        ledger.Resume(Start).Should().BeNull();
    }

    [Test]
    public void Promise_When_RequestsAreOutstanding_Then_ThePromiseShouldReplaceThem()
    {
        var ledger = CreateLoaded();
        ledger.Request(200, before: 0, after: 0, accepted: true, appliedNow: false, Start);
        ledger.Suspend();

        ledger.Promise(840, Start + Frame);

        ledger.OutstandingCount.Should().Be(1);
        ledger.Current(0, Start + Frame).Should().Be(840);
    }

    [Test]
    public void Forget_When_RequestsAreOutstanding_Then_TheScrollViewersOffsetShouldBeCurrent()
    {
        var ledger = CreateLoaded();
        ledger.Request(200, before: 0, after: 0, accepted: true, appliedNow: false, Start);

        ledger.Forget();

        ledger.OutstandingCount.Should().Be(0);
        ledger.Current(130, Start).Should().Be(130);
    }

    private static ScrollRequestLedger CreateLoaded()
    {
        var ledger = new ScrollRequestLedger();
        ledger.Resume(TimeSpan.Zero);
        return ledger;
    }
}
