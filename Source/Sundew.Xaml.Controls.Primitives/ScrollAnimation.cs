// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ScrollAnimation.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;

/// <summary>
/// An ease-out animation of a scroll offset, evaluated against a clock.
/// </summary>
/// <remarks>
/// The target is passed in on every evaluation rather than fixed up front, because the target page can move while the
/// animation runs, when a page above it is realized and turns out taller than estimated say. Retargeting starts a new
/// animation from the current value, so a burst of wheel steps glides on without jumping back.
/// </remarks>
public sealed class ScrollAnimation
{
    private ScrollAnimation(double from, TimeSpan start, TimeSpan duration)
    {
        this.From = from;
        this.Start = start;
        this.Duration = duration;
    }

    /// <summary>
    /// Gets the offset the animation starts from.
    /// </summary>
    public double From { get; }

    /// <summary>
    /// Gets the time the animation starts.
    /// </summary>
    public TimeSpan Start { get; }

    /// <summary>
    /// Gets the duration of the animation.
    /// </summary>
    public TimeSpan Duration { get; }

    /// <summary>
    /// Creates an animation whose duration grows with the distance, from <paramref name="minDuration"/> for a tiny hop
    /// to <paramref name="maxDuration"/> for one viewport or more.
    /// </summary>
    /// <param name="from">The offset to start from.</param>
    /// <param name="to">The offset to end at, which decides the duration.</param>
    /// <param name="now">The current time.</param>
    /// <param name="viewportHeight">The height of the viewport.</param>
    /// <param name="minDuration">The shortest duration.</param>
    /// <param name="maxDuration">The longest duration.</param>
    /// <returns>The animation.</returns>
    public static ScrollAnimation Create(double from, double to, TimeSpan now, double viewportHeight, TimeSpan minDuration, TimeSpan maxDuration)
    {
        var distance = Math.Abs(to - from);
        var viewports = viewportHeight > 0 ? distance / viewportHeight : 1;
        var fraction = PageMath.Clamp(viewports, 0, 1);
        var duration = minDuration + TimeSpan.FromTicks((long)((maxDuration - minDuration).Ticks * fraction));
        return new ScrollAnimation(from, now, duration);
    }

    /// <summary>
    /// Gets a value indicating whether the animation has ended at <paramref name="now"/>.
    /// </summary>
    /// <param name="now">The current time.</param>
    /// <returns><c>true</c> if it has ended.</returns>
    public bool IsCompleteAt(TimeSpan now) => now - this.Start >= this.Duration;

    /// <summary>
    /// Gets the offset at <paramref name="now"/> on the way to <paramref name="to"/>.
    /// </summary>
    /// <param name="now">The current time.</param>
    /// <param name="to">The offset the animation is heading to now.</param>
    /// <returns>The offset.</returns>
    public double ValueAt(TimeSpan now, double to)
    {
        if (this.Duration <= TimeSpan.Zero)
        {
            return to;
        }

        var t = PageMath.Clamp((double)(now - this.Start).Ticks / this.Duration.Ticks, 0, 1);
        return this.From + ((to - this.From) * EaseOutCubic(t));
    }

    /// <summary>
    /// Moves the start by <paramref name="delta"/>, used when content above the viewport changes height.
    /// </summary>
    /// <param name="delta">The distance to move.</param>
    /// <returns>The moved animation.</returns>
    public ScrollAnimation Shift(double delta) => new(this.From + delta, this.Start, this.Duration);

    private static double EaseOutCubic(double t)
    {
        var inverse = 1 - t;
        return 1 - (inverse * inverse * inverse);
    }
}
