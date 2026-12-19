// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InteractionRecognizedEventArgs.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

using System;
using Avalonia.Interactivity;

/// <summary>
/// Tells that the user asked for a context menu, a tooltip or a swipe action, and how.
/// </summary>
public sealed class InteractionRecognizedEventArgs : RoutedEventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="InteractionRecognizedEventArgs"/> class.
    /// </summary>
    /// <param name="trigger">What the user did.</param>
    /// <param name="outcome">What the user asked for.</param>
    /// <param name="elapsed">How long it took from the first contact, when known.</param>
    public InteractionRecognizedEventArgs(InteractionTrigger trigger, InteractionOutcome outcome, TimeSpan? elapsed)
        : this(trigger, outcome, elapsed, null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="InteractionRecognizedEventArgs"/> class.
    /// </summary>
    /// <param name="trigger">What the user did.</param>
    /// <param name="outcome">What the user asked for.</param>
    /// <param name="elapsed">How long it took from the first contact, when known.</param>
    /// <param name="direction">The way of the swipe that asked for a swipe action, or <see langword="null"/>.</param>
    public InteractionRecognizedEventArgs(InteractionTrigger trigger, InteractionOutcome outcome, TimeSpan? elapsed, SwipeDirection? direction)
        : base(Interactions.RecognizedEvent)
    {
        this.Trigger = trigger;
        this.Outcome = outcome;
        this.Elapsed = elapsed;
        this.Direction = direction;
    }

    /// <summary>
    /// Gets what the user did.
    /// </summary>
    public InteractionTrigger Trigger { get; }

    /// <summary>
    /// Gets what the user asked for.
    /// </summary>
    public InteractionOutcome Outcome { get; }

    /// <summary>
    /// Gets how long it took from pressing the contact until the menu or the tooltip opened, when that is known.
    /// </summary>
    public TimeSpan? Elapsed { get; }

    /// <summary>
    /// Gets the way of the swipe, for a swipe action.
    /// </summary>
    public SwipeDirection? Direction { get; }
}
