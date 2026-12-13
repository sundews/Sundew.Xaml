// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ScrollLimitPulseTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls.Primitives.Tests;

using System;
using AwesomeAssertions;
using TUnit.Core;

public class ScrollLimitPulseTests
{
    private static readonly TimeSpan Start = TimeSpan.FromSeconds(1);

    [Test]
    public void StrengthAt_When_NothingWasPushed_Then_ResultShouldBeZeroAndThePulseDone()
    {
        var pulse = new ScrollLimitPulse();

        pulse.Direction.Should().Be(0);
        pulse.StrengthAt(Start).Should().Be(0);
        pulse.IsDoneAt(Start).Should().BeTrue();
    }

    [Test]
    [Arguments(1, 1)]
    [Arguments(-1, -1)]
    [Arguments(5, 1)]
    public void Push_When_Pushed_Then_StrengthShouldBeOnePushTowardThatEnd(int direction, int expectedDirection)
    {
        var pulse = new ScrollLimitPulse();

        pulse.Push(direction, Start);

        pulse.Direction.Should().Be(expectedDirection);
        pulse.StrengthAt(Start).Should().Be(ScrollLimitPulse.PushStrength);
        pulse.IsDoneAt(Start).Should().BeFalse();
    }

    [Test]
    public void Push_When_PushedAgainWhileHolding_Then_StrengthShouldAccumulate()
    {
        var pulse = new ScrollLimitPulse();
        var hold = ScrollLimitPulse.Hold / 2;

        pulse.Push(+1, Start);
        pulse.Push(+1, Start + hold);

        // A push held at full strength is added to in full; two pushes already reach the cap.
        pulse.StrengthAt(Start + hold).Should().BeGreaterThan(ScrollLimitPulse.PushStrength);
        pulse.StrengthAt(Start + hold).Should().BeApproximately(Math.Min(1, 2 * ScrollLimitPulse.PushStrength), 1e-9);
    }

    [Test]
    public void Push_When_PushedManyTimes_Then_StrengthShouldStopAtTheCap()
    {
        var pulse = new ScrollLimitPulse();

        for (var i = 0; i < 10; i++)
        {
            pulse.Push(+1, Start);
        }

        pulse.StrengthAt(Start).Should().Be(1);
    }

    [Test]
    public void Push_When_PushedAgainWhileFading_Then_ItShouldAddToWhatIsLeft()
    {
        var pulse = new ScrollLimitPulse();
        var halfFaded = Start + ScrollLimitPulse.Hold + (ScrollLimitPulse.Fade / 2);

        pulse.Push(+1, Start);
        var left = pulse.StrengthAt(halfFaded);
        pulse.Push(+1, halfFaded);

        pulse.StrengthAt(halfFaded).Should().BeApproximately(left + ScrollLimitPulse.PushStrength, 1e-9);
    }

    [Test]
    public void StrengthAt_When_ThePushingStops_Then_ItShouldHoldThenFadeToZeroByHoldPlusFade()
    {
        var pulse = new ScrollLimitPulse();
        pulse.Push(+1, Start);

        pulse.StrengthAt(Start + ScrollLimitPulse.Hold).Should().Be(ScrollLimitPulse.PushStrength);

        // The fade eases out: half way through it a quarter is left.
        pulse.StrengthAt(Start + ScrollLimitPulse.Hold + (ScrollLimitPulse.Fade / 2)).Should().BeApproximately(ScrollLimitPulse.PushStrength * 0.25, 1e-9);
        pulse.StrengthAt(Start + ScrollLimitPulse.Hold + ScrollLimitPulse.Fade).Should().Be(0);
        pulse.IsDoneAt(Start + ScrollLimitPulse.Hold + ScrollLimitPulse.Fade).Should().BeTrue();
        pulse.IsDoneAt(Start + ScrollLimitPulse.Hold + ScrollLimitPulse.Fade - TimeSpan.FromMilliseconds(10)).Should().BeFalse();
    }

    [Test]
    public void StrengthAt_When_ThePushingStops_Then_ItShouldNeverGrow()
    {
        var pulse = new ScrollLimitPulse();
        pulse.Push(+1, Start);

        var previous = pulse.StrengthAt(Start);
        for (var ms = 10; ms <= 500; ms += 10)
        {
            var strength = pulse.StrengthAt(Start + TimeSpan.FromMilliseconds(ms));
            strength.Should().BeLessThanOrEqualTo(previous);
            previous = strength;
        }
    }

    [Test]
    public void Push_When_TheDirectionChanges_Then_StrengthShouldStartOver()
    {
        var pulse = new ScrollLimitPulse();

        pulse.Push(+1, Start);
        pulse.Push(+1, Start);
        pulse.Push(-1, Start);

        // Pushing against the other end is a new gesture, not more of the old one.
        pulse.Direction.Should().Be(-1);
        pulse.StrengthAt(Start).Should().Be(ScrollLimitPulse.PushStrength);
    }

    [Test]
    public void Clear_When_Pushed_Then_NothingShouldBeLeft()
    {
        var pulse = new ScrollLimitPulse();
        pulse.Push(+1, Start);

        pulse.Clear();

        pulse.Direction.Should().Be(0);
        pulse.StrengthAt(Start).Should().Be(0);
        pulse.IsDoneAt(Start).Should().BeTrue();
    }

    [Test]
    public void Push_When_PushedAfterClear_Then_StrengthShouldBeOnePush()
    {
        var pulse = new ScrollLimitPulse();
        pulse.Push(+1, Start);
        pulse.Push(+1, Start);
        pulse.Clear();

        pulse.Push(+1, Start);

        pulse.StrengthAt(Start).Should().Be(ScrollLimitPulse.PushStrength);
    }

    [Test]
    [Arguments(1d, 100d, 0.9d)] // A long thumb: never more than 10 units.
    [Arguments(1d, 20d, 0.75d)] // A short thumb: never more than a quarter of it.
    [Arguments(0.5d, 100d, 0.95d)]
    [Arguments(0.5d, 20d, 0.875d)]
    [Arguments(2d, 100d, 0.9d)] // Strength beyond 1 is clamped.
    [Arguments(-1d, 100d, 1d)]
    [Arguments(0d, 100d, 1d)]
    [Arguments(1d, 0d, 1d)]
    [Arguments(1d, -5d, 1d)]
    public void ThumbScale_When_Squashed_Then_ResultShouldBeCappedAtAQuarterOfTheThumbAndTenUnits(double strength, double thumbLength, double expected)
    {
        ScrollLimitPulse.ThumbScale(strength, thumbLength).Should().BeApproximately(expected, 1e-9);
    }
}
