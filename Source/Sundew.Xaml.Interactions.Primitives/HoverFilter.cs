// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HoverFilter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

using System;

/// <summary>
/// Tells a person moving the mouse apart from the cursor moves a platform makes on its own after a finger, so that a
/// tooltip is not shown for hovering where a finger was just lifted.
/// </summary>
/// <remarks>
/// Windows moves the mouse cursor to where a finger is lifted, which reads as the mouse arriving there, and a framework
/// repeats the last mouse position when it hit tests again after the scene changed. Neither is a person hovering. So
/// once a finger was used, a mouse move counts only when it lands somewhere new that is not where the finger was last
/// seen, and hovering is believed again on the second move that counts: the first may be the cursor moved to where a
/// finger was lifted unseen, as when a list took the contact to pan. A pen hovers for real, and a mouse button pressed is
/// the mouse in use.
/// </remarks>
public sealed class HoverFilter
{
    private const double Repeat = 0.5;
    private const int MovesToBelieve = 2;
    private readonly double slop;
    private ContactPoint? lastMouse;
    private ContactPoint? lastFinger;
    private int countedMoves;

    /// <summary>
    /// Initializes a new instance of the <see cref="HoverFilter"/> class.
    /// </summary>
    /// <param name="slop">How far from where a finger was last seen the cursor may be put and still be the finger's.</param>
    public HoverFilter(double slop)
    {
        this.slop = slop;
    }

    /// <summary>
    /// Gets a value indicating whether a tooltip shown for hovering would be shown for a person hovering.
    /// </summary>
    public bool IsHoverBelieved { get; private set; } = true;

    /// <summary>
    /// A finger was pressed, moved or lifted at <paramref name="point"/>.
    /// </summary>
    /// <param name="point">Where.</param>
    public void Finger(ContactPoint point)
    {
        this.IsHoverBelieved = false;
        this.lastFinger = point;
        this.countedMoves = 0;
    }

    /// <summary>
    /// A pen hovered, was pressed or moved.
    /// </summary>
    public void Pen()
    {
        this.IsHoverBelieved = true;
    }

    /// <summary>
    /// A mouse button was pressed.
    /// </summary>
    public void MousePressed()
    {
        this.IsHoverBelieved = true;
    }

    /// <summary>
    /// The mouse moved, or was said to, to <paramref name="point"/>.
    /// </summary>
    /// <param name="point">Where.</param>
    public void MouseMoved(ContactPoint point)
    {
        var isRepeat = this.lastMouse is { } last && Distance(last, point) < Repeat;
        this.lastMouse = point;
        if (this.IsHoverBelieved || isRepeat || (this.lastFinger is { } finger && Distance(finger, point) <= this.slop))
        {
            return;
        }

        this.countedMoves++;
        if (this.countedMoves >= MovesToBelieve)
        {
            this.IsHoverBelieved = true;
        }
    }

    private static double Distance(ContactPoint a, ContactPoint b)
    {
        var x = a.X - b.X;
        var y = a.Y - b.Y;
        return Math.Sqrt((x * x) + (y * y));
    }
}
