// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageSnapGeometryTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls.Primitives.Tests;

using System.Linq;
using AwesomeAssertions;
using TUnit.Core;

public class PageSnapGeometryTests
{
    [Test]
    public void StartOf_When_PagesAreLaidOut_Then_ZonesShouldStartAtThePageTopLessTheInsetAndEndWhenThePageBottomIsVisible()
    {
        var geometry = CreateGeometry();

        Enumerable.Range(0, 4).Select(geometry.StartOf).Should().Equal(0d, 320d, 1140d, 1360d);
        Enumerable.Range(0, 4).Select(geometry.EndOf).Should().Equal(0d, 640d, 1140d, 1360d);
        geometry.IsOversized(0).Should().BeFalse();
        geometry.IsOversized(1).Should().BeTrue();
    }

    [Test]
    [Arguments(0d, 320d)]
    [Arguments(320d, 520d)]
    [Arguments(520d, 640d)]
    [Arguments(640d, 1140d)]
    [Arguments(1140d, 1360d)]
    [Arguments(1360d, 1360d)]
    public void Next_When_Stepping_Then_ResultShouldWalkThePagesAndScrollThroughOversizedPages(double from, double expected)
    {
        CreateGeometry().Next(from, step: 200).Should().Be(expected);
    }

    [Test]
    [Arguments(1360d, 1140d)]
    [Arguments(1140d, 640d)]
    [Arguments(640d, 440d)]
    [Arguments(440d, 320d)]
    [Arguments(320d, 0d)]
    [Arguments(0d, 0d)]
    public void Previous_When_Stepping_Then_ResultShouldShowTheEndOfAnOversizedPageFirst(double from, double expected)
    {
        CreateGeometry().Previous(from, step: 200).Should().Be(expected);
    }

    [Test]
    [Arguments(100d, 0d)]
    [Arguments(250d, 320d)]
    [Arguments(500d, 500d)]
    [Arguments(800d, 640d)]
    [Arguments(1000d, 1140d)]
    [Arguments(5000d, 1360d)]
    [Arguments(-50d, 0d)]
    public void Nearest_When_AnyOffset_Then_ResultShouldBeInsideAZone(double from, double expected)
    {
        CreateGeometry().Nearest(from).Should().Be(expected);
    }

    [Test]
    [Arguments(0d, 0)]
    [Arguments(500d, 1)]
    [Arguments(800d, 1)]
    [Arguments(1000d, 2)]
    [Arguments(1140d, 2)]
    [Arguments(1360d, 3)]
    public void ActiveIndexAt_When_AnyOffset_Then_ResultShouldFollowTheZonesThenAProbeLine(double offset, int expected)
    {
        CreateGeometry().ActiveIndexAt(offset).Should().Be(expected);
    }

    [Test]
    public void ZoneAt_When_TheOffsetIsBetweenZones_Then_ResultShouldBeMinusOne()
    {
        var geometry = CreateGeometry();

        geometry.ZoneAt(500).Should().Be(1);
        geometry.ZoneAt(800).Should().Be(-1);
    }

    [Test]
    public void Next_When_TheContentIsShorterThanTheViewport_Then_NothingShouldEverMove()
    {
        var geometry = new PageSnapGeometry([0], [100], viewportHeight: 500, maxOffset: 0, inset: 10);

        geometry.Next(0, 200).Should().Be(0);
        geometry.Previous(0, 200).Should().Be(0);
        geometry.Nearest(40).Should().Be(0);
        geometry.ActiveIndexAt(0).Should().Be(0);
    }

    [Test]
    public void ActiveIndexAt_When_ThereAreNoPages_Then_TheGeometryShouldBeInert()
    {
        var geometry = new PageSnapGeometry([], [], viewportHeight: 500, maxOffset: 0, inset: 10);

        geometry.ActiveIndexAt(0).Should().Be(-1);
        geometry.Next(0, 200).Should().Be(0);
        geometry.Nearest(0).Should().Be(0);
    }

    // Viewport 500, inset 10, spacing 20 between pages.
    // Page 0: top 10,   height 300  -> zone [0, 0]
    // Page 1: top 330,  height 800  -> zone [320, 640] (oversized)
    // Page 2: top 1150, height 200  -> zone [1140, 1140]
    // Page 3: top 1370, height 300  -> zone [1360, 1360] (reachable thanks to the trailing space)
    private static PageSnapGeometry CreateGeometry() =>
        new([10, 330, 1150, 1370], [300, 800, 200, 300], viewportHeight: 500, maxOffset: 1360, inset: 10);
}
