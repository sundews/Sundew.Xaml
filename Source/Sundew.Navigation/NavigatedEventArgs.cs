// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigatedEventArgs.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;

/// <summary>
/// Event arguments for <see cref="INavigator.Navigated"/>.
/// </summary>
public sealed class NavigatedEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NavigatedEventArgs"/> class.
    /// </summary>
    /// <param name="mode">The mode.</param>
    /// <param name="from">The entry that was left.</param>
    /// <param name="to">The entry that is shown.</param>
    public NavigatedEventArgs(NavigationMode mode, NavigationEntry? from, NavigationEntry to)
    {
        this.Mode = mode;
        this.From = from;
        this.To = to;
    }

    /// <summary>
    /// Gets the mode, which a host uses to choose the direction of a transition.
    /// </summary>
    public NavigationMode Mode { get; }

    /// <summary>
    /// Gets the entry that was left, or <c>null</c> if there was none.
    /// </summary>
    public NavigationEntry? From { get; }

    /// <summary>
    /// Gets the entry that is shown.
    /// </summary>
    public NavigationEntry To { get; }
}
