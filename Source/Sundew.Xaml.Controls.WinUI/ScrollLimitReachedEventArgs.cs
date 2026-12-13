// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ScrollLimitReachedEventArgs.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;
using Microsoft.UI.Xaml.Controls;

/// <summary>
/// Provides data for <see cref="PageStack.ScrollLimitReached"/>.
/// </summary>
/// <param name="scroller">The scroll viewer that is at its end.</param>
/// <param name="direction">+1 if the wheel pushed against its bottom, -1 if against its top.</param>
public sealed class ScrollLimitReachedEventArgs(ScrollViewer scroller, int direction) : EventArgs
{
    /// <summary>
    /// Gets the scroll viewer that is at its end.
    /// </summary>
    public ScrollViewer Scroller { get; } = scroller;

    /// <summary>
    /// Gets the end that was pushed against: +1 the bottom, -1 the top.
    /// </summary>
    public int Direction { get; } = direction;
}
