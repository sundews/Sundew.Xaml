// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HoverFilterTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions.Primitives.Tests;

using AwesomeAssertions;
using TUnit.Core;

/// <summary>
/// How the cursor moves a platform makes after a finger are told apart from a person hovering with the mouse. The
/// sequences are the ones Windows produced for a hold and a tap.
/// </summary>
public class HoverFilterTests
{
    private const double Slop = 8;

    private static readonly ContactPoint Cursor = new(272, 110);

    private static readonly ContactPoint Finger = new(400, 238);

    [Test]
    public void IsHoverBelieved_When_OnlyTheMouseWasUsed_Then_ItShouldBeTrue()
    {
        var filter = new HoverFilter(Slop);

        filter.MouseMoved(Cursor);

        filter.IsHoverBelieved.Should().BeTrue();
    }

    [Test]
    public void IsHoverBelieved_When_TheCursorWasPutWhereTheFingerWasLifted_Then_ItShouldBeFalse()
    {
        var filter = new HoverFilter(Slop);
        filter.MouseMoved(Cursor);

        filter.Finger(Finger);
        filter.MouseMoved(Cursor);
        filter.MouseMoved(new ContactPoint(Finger.X + 0.4, Finger.Y));
        filter.MouseMoved(new ContactPoint(Finger.X + 0.4, Finger.Y));

        filter.IsHoverBelieved.Should().BeFalse("the cursor only repeated where it was, then went to where the finger was lifted");
    }

    [Test]
    public void IsHoverBelieved_When_TheCursorWasPutWhereAFingerWasLiftedUnseen_Then_ItShouldStillBeFalse()
    {
        var filter = new HoverFilter(Slop);
        filter.Finger(Finger);

        filter.MouseMoved(new ContactPoint(Finger.X, Finger.Y + 300));

        filter.IsHoverBelieved.Should().BeFalse("a list that pans takes the contact, and where it was lifted is not seen");
    }

    [Test]
    public void IsHoverBelieved_When_TheMouseWasMovedAfterAFinger_Then_ItShouldBeTrue()
    {
        var filter = new HoverFilter(Slop);
        filter.Finger(Finger);

        filter.MouseMoved(new ContactPoint(Finger.X + 0.4, Finger.Y));
        filter.MouseMoved(new ContactPoint(Finger.X + 20, Finger.Y));
        filter.MouseMoved(new ContactPoint(Finger.X + 40, Finger.Y));

        filter.IsHoverBelieved.Should().BeTrue();
    }

    [Test]
    public void IsHoverBelieved_When_AMouseButtonWasPressedAfterAFinger_Then_ItShouldBeTrue()
    {
        var filter = new HoverFilter(Slop);
        filter.Finger(Finger);

        filter.MousePressed();

        filter.IsHoverBelieved.Should().BeTrue();
    }

    [Test]
    public void IsHoverBelieved_When_APenHoveredAfterAFinger_Then_ItShouldBeTrue()
    {
        var filter = new HoverFilter(Slop);
        filter.Finger(Finger);

        filter.Pen();

        filter.IsHoverBelieved.Should().BeTrue();
    }

    [Test]
    public void IsHoverBelieved_When_AFingerIsUsedAgain_Then_TheMovesCountedBeforeShouldNotCount()
    {
        var filter = new HoverFilter(Slop);
        filter.Finger(Finger);
        filter.MouseMoved(new ContactPoint(Finger.X, Finger.Y + 300));

        filter.Finger(Finger);
        filter.MouseMoved(new ContactPoint(Finger.X, Finger.Y + 200));

        filter.IsHoverBelieved.Should().BeFalse();
    }
}
