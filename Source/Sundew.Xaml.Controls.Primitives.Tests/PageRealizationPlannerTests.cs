// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageRealizationPlannerTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls.Primitives.Tests;

using System.Linq;
using AwesomeAssertions;
using TUnit.Core;

public class PageRealizationPlannerTests
{
    private static readonly double[] Tops = [0, 600, 1200, 1800, 2400, 3000, 3600, 4200];
    private static readonly double[] Heights = [580, 580, 580, 580, 580, 580, 580, 580];

    [Test]
    public void Plan_When_TheViewportIsOnTheActivePage_Then_ResultShouldBeThePagesWithinTheRadius()
    {
        var plan = PageRealizationPlanner.Plan(Tops, Heights, activeIndex: 4, radius: 1, viewportTop: 2400, viewportHeight: 500);

        Realized(plan).Should().Equal(3, 4, 5);
    }

    [Test]
    public void Plan_When_TheViewportIsFarFromTheActivePage_Then_ResultShouldAlsoHaveThePagesInTheViewport()
    {
        // While the scrollbar is dragged across far pages, say: what is on screen must have controls.
        var plan = PageRealizationPlanner.Plan(Tops, Heights, activeIndex: 0, radius: 1, viewportTop: 3500, viewportHeight: 500);

        Realized(plan).Should().Equal(0, 1, 5, 6);
    }

    [Test]
    public void Plan_When_TheRadiusReachesPastTheEnds_Then_ResultShouldBeClamped()
    {
        Realized(PageRealizationPlanner.Plan(Tops, Heights, 0, 2, 0, 500)).Should().Equal(0, 1, 2);
        Realized(PageRealizationPlanner.Plan(Tops, Heights, 7, 2, 4200, 500)).Should().Equal(5, 6, 7);
    }

    [Test]
    public void Plan_When_TheActiveIndexIsOutOfRange_Then_ItShouldBeClamped()
    {
        Realized(PageRealizationPlanner.Plan(Tops, Heights, 99, 1, 4200, 500)).Should().Equal(6, 7);
    }

    [Test]
    [Arguments(0)]
    [Arguments(4)]
    [Arguments(7)]
    public void Plan_When_TheRadiusIsIntMaxValue_Then_ResultShouldBeEveryPage(int activeIndex)
    {
        Realized(PageRealizationPlanner.Plan(Tops, Heights, activeIndex, int.MaxValue, Tops[activeIndex], 500)).Should().Equal(0, 1, 2, 3, 4, 5, 6, 7);
    }

    [Test]
    public void Plan_When_PagesAreKept_Then_ResultShouldAlsoHaveThem()
    {
        bool[] keep = [true, false, false, false, false, false, false, true];

        var plan = PageRealizationPlanner.Plan(Tops, Heights, activeIndex: 4, radius: 0, viewportTop: 2400, viewportHeight: 500, keep);

        Realized(plan).Should().Equal(0, 4, 7);
    }

    [Test]
    public void Plan_When_ThereAreMoreKeepFlagsThanPages_Then_TheExtraFlagsShouldBeIgnored()
    {
        var keep = new bool[10];
        keep[1] = true;
        keep[9] = true;

        var plan = PageRealizationPlanner.Plan(Tops, Heights, activeIndex: 4, radius: 0, viewportTop: 2400, viewportHeight: 500, keep);

        plan.Should().HaveCount(8);
        Realized(plan).Should().Equal(1, 4);
    }

    private static int[] Realized(bool[] plan) => [.. Enumerable.Range(0, plan.Length).Where(i => plan[i])];
}
