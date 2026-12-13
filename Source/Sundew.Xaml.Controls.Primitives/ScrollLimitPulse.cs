// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ScrollLimitPulse.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;

/// <summary>
/// The strength, over time, of the feedback that a scroll viewer is at its end: every push against the end adds to
/// it, up to a cap, and once the pushing stops it holds briefly and then fades out.
/// </summary>
/// <remarks>
/// This follows the platform conventions for overscroll, Android's edge effect and GTK's overshoot gradient: the
/// feedback is in proportion to the push, it decays after the last input, and it is cleared at once when the user
/// scrolls the other way.
/// </remarks>
public sealed class ScrollLimitPulse
{
    /// <summary>
    /// How much one push adds to the strength.
    /// </summary>
    public const double PushStrength = 0.55;

    /// <summary>
    /// How long the strength holds after the last push before it starts to fade.
    /// </summary>
    public static readonly TimeSpan Hold = TimeSpan.FromMilliseconds(90);

    /// <summary>
    /// How long the strength takes to fade out.
    /// </summary>
    public static readonly TimeSpan Fade = TimeSpan.FromMilliseconds(360);

    private double peak;
    private TimeSpan lastPush;

    /// <summary>
    /// Gets the end that was pushed against: +1 the bottom, -1 the top, 0 none.
    /// </summary>
    public int Direction { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the pulse has faded out at <paramref name="now"/>.
    /// </summary>
    /// <param name="now">The current time.</param>
    /// <returns><c>true</c> if nothing is left to show.</returns>
    public bool IsDoneAt(TimeSpan now) => this.Direction == 0 || this.StrengthAt(now) <= 0;

    /// <summary>
    /// Pushes against an end.
    /// </summary>
    /// <param name="direction">+1 for the bottom, -1 for the top.</param>
    /// <param name="now">The current time.</param>
    public void Push(int direction, TimeSpan now)
    {
        direction = Math.Sign(direction);
        var current = direction == this.Direction ? this.StrengthAt(now) : 0;
        this.Direction = direction;
        this.peak = Math.Min(1, current + PushStrength);
        this.lastPush = now;
    }

    /// <summary>
    /// Clears the pulse, when the user scrolls the other way say.
    /// </summary>
    public void Clear()
    {
        this.Direction = 0;
        this.peak = 0;
    }

    /// <summary>
    /// Gets the strength at <paramref name="now"/>, from 0 for nothing to 1 for the strongest feedback.
    /// </summary>
    /// <param name="now">The current time.</param>
    /// <returns>The strength.</returns>
    public double StrengthAt(TimeSpan now)
    {
        if (this.Direction == 0)
        {
            return 0;
        }

        var elapsed = now - this.lastPush - Hold;
        if (elapsed <= TimeSpan.Zero)
        {
            return this.peak;
        }

        var t = (double)elapsed.Ticks / Fade.Ticks;
        if (t >= 1)
        {
            return 0;
        }

        // Ease out: most of the fade happens early, so that the end of it does not linger.
        var remaining = 1 - t;
        return this.peak * remaining * remaining;
    }

    /// <summary>
    /// Gets how much a scrollbar thumb is squashed against the end at a given strength.
    /// </summary>
    /// <param name="strength">The strength.</param>
    /// <param name="thumbLength">The length of the thumb.</param>
    /// <returns>The scale of the thumb along the scrolling axis, anchored at the end it was pushed against.</returns>
    public static double ThumbScale(double strength, double thumbLength)
    {
        if (thumbLength <= 0)
        {
            return 1;
        }

        // A quarter of the thumb at most, and never more than a few units, so that a long thumb is not crushed.
        var squash = Math.Min(thumbLength * 0.25, 10) * PageMath.Clamp(strength, 0, 1);
        return (thumbLength - squash) / thumbLength;
    }
}
