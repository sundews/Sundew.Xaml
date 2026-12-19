// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ContactRecognizerOptions.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

using System;

/// <summary>
/// The distances and times a <see cref="ContactRecognizer"/> tells taps, swipes and holds apart by.
/// </summary>
public sealed record ContactRecognizerOptions
{
    /// <summary>
    /// Gets the default options.
    /// </summary>
    public static ContactRecognizerOptions Default { get; } = new();

    /// <summary>
    /// Gets how far a contact may move and still be a tap or a hold. The default is 8, a little under the 10 pixel
    /// touch slop Avalonia and Android use for a tap, since this decides the direction of a drag rather than ending a tap.
    /// </summary>
    public double Slop { get; init; } = 8;

    /// <summary>
    /// Gets how far a swipe has to go sideways before releasing it asks for the context menu. The default is 40, short
    /// enough to be a flick of the finger and long enough not to happen while tapping.
    /// </summary>
    public double SwipeDistance { get; init; } = 40;

    /// <summary>
    /// Gets how many times longer than its vertical part the horizontal part of a drag has to be for the drag to be a
    /// swipe. The default of 1.5 accepts drags within about 34 degrees of horizontal, and leaves steeper ones to a list
    /// that pans vertically.
    /// </summary>
    public double DirectionRatio { get; init; } = 1.5;

    /// <summary>
    /// Gets how long a contact has to be held still before it asks for help. The default is 500 ms, the long press
    /// time of iOS and of Android before version 12.
    /// </summary>
    public TimeSpan HoldDuration { get; init; } = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// Gets how long a tooltip shown by a hold stays after the contact is released. The default is 2.5 s, the time
    /// Android keeps a tooltip shown by a long press.
    /// </summary>
    public TimeSpan HelpLinger { get; init; } = TimeSpan.FromMilliseconds(2500);

    /// <summary>
    /// Gets how much of a swipe beyond the swipe distance the element still follows, from 0 to 1. Below 1, the element
    /// resists being pulled further, which tells the user that letting go now opens the menu.
    /// </summary>
    public double OvershootFactor { get; init; } = 0.25;

    /// <summary>
    /// Gets how far across an element a swipe has to go to run its action, where it has one for that way, as a fraction
    /// of the element's width. The default is 0.5, about where a full swipe in iOS Mail runs its action. It is never less
    /// than the swipe distance and the detent past it, and another swipe distance beyond that, and never more than
    /// <see cref="SwipeActionMaxDistance"/>.
    /// </summary>
    public double SwipeActionFraction { get; init; } = 0.5;

    /// <summary>
    /// Gets the furthest a swipe ever has to go to run an action. Half of a row on a phone is a thumb's sweep, but half
    /// of a row on a tablet or a desktop window is more than a finger travels in one swipe, so that every swipe would
    /// stop short of the action. The default is 160, about half a phone's width.
    /// </summary>
    public double SwipeActionMaxDistance { get; init; } = 160;

    /// <summary>
    /// Gets how far past the swipe distance an element resists a swipe that could go on to an action, as it resists a
    /// swipe that cannot. Past the detent it follows the contact again. The stop tells the user that letting go opens
    /// the menu and that going on asks for more, so that a swipe meant for the menu does not run the action by
    /// overshooting. The default is 40.
    /// </summary>
    public double SwipeActionDetent { get; init; } = 40;

    /// <summary>
    /// Gets how far from the point a finger touches the help it asked for keeps, so that it starts clear of the
    /// fingertip rather than under its edge. The default is 32, about 8 mm: half the width of an adult fingertip.
    /// </summary>
    public double FingerClearance { get; init; } = 32;
}
