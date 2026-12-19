// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HelpPlacementTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions.Primitives.Tests;

using AwesomeAssertions;
using TUnit.Core;

/// <summary>
/// Where help asked for with a finger goes: above it, beside it when there is no room above, never below it.
/// </summary>
public class HelpPlacementTests
{
    private const double Width = 160;

    private const double Height = 40;

    private const double Area = 800;

    private const double Clearance = 32;

    [Test]
    public void Choose_When_ThereIsRoomAboveTheFinger_Then_ItShouldBeAbove()
    {
        var side = HelpPlacement.Choose(new ContactPoint(400, Clearance + Height), Width, Height, Area, Clearance);

        side.Should().Be(HelpSide.Above);
    }

    [Test]
    public void Choose_When_TheFingerIsTooNearTheTop_Then_ItShouldBeLeftOfIt()
    {
        var side = HelpPlacement.Choose(new ContactPoint(400, Clearance + Height - 1), Width, Height, Area, Clearance);

        side.Should().Be(HelpSide.Left);
    }

    [Test]
    public void Choose_When_TheFingerIsTooNearTheTopAndTheLeft_Then_ItShouldBeRightOfIt()
    {
        var side = HelpPlacement.Choose(new ContactPoint(Clearance + Width - 1, 10), Width, Height, Area, Clearance);

        side.Should().Be(HelpSide.Right);
    }

    [Test]
    [Arguments(150, HelpSide.Right)]
    [Arguments(250, HelpSide.Left)]
    public void Choose_When_TheHelpFitsOnNeitherSide_Then_ItShouldBeOnTheSideWithMoreRoom(double x, HelpSide expected)
    {
        var side = HelpPlacement.Choose(new ContactPoint(x, 10), 300, Height, 400, Clearance);

        side.Should().Be(expected);
    }
}
