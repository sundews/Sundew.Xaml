// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IPageStackHost.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System.Collections.Generic;

/// <summary>
/// What a <see cref="PageStackController"/> needs of the control that hosts it: a scroll viewer to move, a panel that
/// lays the pages out and makes controls for them, a clock and a timer.
/// </summary>
public interface IPageStackHost
{
    /// <summary>
    /// Gets the viewport height to lay pages out for. The height the control is being measured with comes first: a
    /// scroll viewer only learns a new viewport after its content is arranged, and an extent computed for the old one
    /// would make it clamp the offset.
    /// </summary>
    double ViewportHeight { get; }

    /// <summary>
    /// Gets the gap kept between a snapped page edge and the viewport edge, which is the stack's top padding.
    /// </summary>
    double Inset { get; }

    /// <summary>
    /// Gets how many pages before and after the active page keep their controls.
    /// </summary>
    int RealizationRadius { get; }

    /// <summary>
    /// Gets a value indicating whether pages keep their controls once they have them, rather than losing them when
    /// they are neither within <see cref="RealizationRadius"/> of the active page nor in the viewport.
    /// </summary>
    bool KeepPagesRealized { get; }

    /// <summary>
    /// Gets the scroll offset of the scroll viewer.
    /// </summary>
    double CurrentOffset { get; }

    /// <summary>
    /// Gets a value indicating whether scrolling may animate, which it cannot when animation is turned off or no
    /// frames are coming because the control is not shown.
    /// </summary>
    bool CanAnimate { get; }

    /// <summary>
    /// Gets the number of pages the panel has laid out.
    /// </summary>
    int LaidOutCount { get; }

    /// <summary>
    /// Gets the top of each page, from the panel's last measure.
    /// </summary>
    IReadOnlyList<double> Tops { get; }

    /// <summary>
    /// Gets the height of each page (measured, remembered or estimated), from the panel's last measure.
    /// </summary>
    IReadOnlyList<double> Heights { get; }

    /// <summary>
    /// Gets the total height of the panel, including the trailing space that lets the last page snap.
    /// </summary>
    double ExtentHeight { get; }

    /// <summary>
    /// Scrolls the scroll viewer.
    /// </summary>
    /// <param name="offset">The offset to scroll to, already clamped to the stack's own geometry.</param>
    /// <returns>
    /// The offset the scroll viewer is at, or will be at once it applies a deferred change. It is less than asked for
    /// when the scroll viewer clamped against an extent that has not caught up with a layout change.
    /// </returns>
    double ScrollTo(double offset);

    /// <summary>
    /// Replaces the pages of the panel.
    /// </summary>
    /// <param name="items">The pages.</param>
    /// <param name="map">Each old page's new index, -1 if it is gone, so that the panel can keep their controls.</param>
    void SetItems(IReadOnlyList<object?> items, int[] map);

    /// <summary>
    /// Realizes and unrealizes pages so that exactly the flagged ones have controls.
    /// </summary>
    /// <param name="plan">A flag per page.</param>
    void ApplyRealization(bool[] plan);

    /// <summary>
    /// Gets a value indicating whether a page has controls.
    /// </summary>
    /// <param name="index">The page.</param>
    /// <returns><c>true</c> if the page has controls.</returns>
    bool IsRealized(int index);

    /// <summary>
    /// Asks for <see cref="PageStackController.OnFrame"/> to be called once before the next frame is drawn. The times
    /// passed to it must come from one clock that only moves forward, at least for as long as an animation runs.
    /// </summary>
    /// <returns>
    /// <c>true</c> if a frame will come; <c>false</c> if none will, and an animation then jumps to its end instead.
    /// </returns>
    bool RequestFrame();

    /// <summary>
    /// Starts, or restarts, the timer that calls <see cref="PageStackController.OnSettleTimerElapsed"/> once free
    /// scrolling has paused for <see cref="PageStackController.SettleDelay"/>.
    /// </summary>
    void StartSettleTimer();

    /// <summary>
    /// Stops the settle timer.
    /// </summary>
    void StopSettleTimer();

    /// <summary>
    /// Tells the host that the active page changed, so that it can update its property without scrolling again.
    /// </summary>
    /// <param name="index">The active page.</param>
    void OnActiveIndexChanged(int index);
}
