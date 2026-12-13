// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ScrollAnimationTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls.Primitives.Tests;

using System;
using System.Linq;
using AwesomeAssertions;
using TUnit.Core;

public class ScrollAnimationTests
{
    private static readonly TimeSpan Min = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan Max = TimeSpan.FromMilliseconds(400);

    [Test]
    public void ValueAt_When_TheAnimationRuns_Then_ResultShouldStartAtFromAndEndAtTo()
    {
        var animation = ScrollAnimation.Create(100, 600, TimeSpan.FromSeconds(1), viewportHeight: 500, Min, Max);

        animation.ValueAt(TimeSpan.FromSeconds(1), 600).Should().Be(100);
        animation.ValueAt(TimeSpan.FromSeconds(10), 600).Should().Be(600);
        animation.IsCompleteAt(TimeSpan.FromSeconds(1) + Max).Should().BeTrue();
    }

    [Test]
    public void ValueAt_When_TheAnimationRuns_Then_ResultShouldMoveMonotonicallyAndDecelerate()
    {
        var animation = ScrollAnimation.Create(0, 500, TimeSpan.Zero, viewportHeight: 500, Min, Max);
        var samples = Enumerable.Range(0, 11).Select(i => animation.ValueAt(animation.Duration * (i / 10.0), 500)).ToArray();

        for (var i = 1; i < samples.Length; i++)
        {
            samples[i].Should().BeGreaterThanOrEqualTo(samples[i - 1]);
        }

        // Ease-out moves fastest at the start.
        (samples[1] - samples[0]).Should().BeGreaterThan(samples[10] - samples[9]);
    }

    [Test]
    public void Create_When_TheDistanceGrows_Then_DurationShouldGrowUpToOneViewport()
    {
        var shortHop = ScrollAnimation.Create(0, 50, TimeSpan.Zero, viewportHeight: 500, Min, Max);
        var oneViewport = ScrollAnimation.Create(0, 500, TimeSpan.Zero, viewportHeight: 500, Min, Max);
        var far = ScrollAnimation.Create(0, 5000, TimeSpan.Zero, viewportHeight: 500, Min, Max);

        shortHop.Duration.Should().BeLessThan(oneViewport.Duration);
        oneViewport.Duration.Should().Be(Max);
        far.Duration.Should().Be(Max);
    }

    [Test]
    public void Shift_When_Called_Then_TheStartShouldMove()
    {
        var animation = ScrollAnimation.Create(0, 500, TimeSpan.Zero, viewportHeight: 500, Min, Max).Shift(30);

        animation.From.Should().Be(30);
        animation.ValueAt(TimeSpan.Zero, 530).Should().Be(30);
    }

    [Test]
    public void ValueAt_When_TheTargetMovesWhileRunning_Then_ResultShouldFollowIt()
    {
        var animation = ScrollAnimation.Create(0, 500, TimeSpan.Zero, viewportHeight: 500, Min, Max);

        animation.ValueAt(animation.Duration, 700).Should().Be(700);
        animation.ValueAt(animation.Duration / 2, 700).Should().BeGreaterThan(animation.ValueAt(animation.Duration / 2, 500));
    }
}
