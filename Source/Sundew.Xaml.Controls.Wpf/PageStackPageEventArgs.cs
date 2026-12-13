// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageStackPageEventArgs.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;
using System.Windows;

/// <summary>
/// Provides data for <see cref="PageStack.PageRealized"/> and <see cref="PageStack.PageUnrealized"/>.
/// </summary>
/// <param name="index">The page.</param>
/// <param name="item">The item the page shows.</param>
/// <param name="container">The control showing the page.</param>
public sealed class PageStackPageEventArgs(int index, object? item, FrameworkElement container) : EventArgs
{
    /// <summary>
    /// Gets the page.
    /// </summary>
    public int Index { get; } = index;

    /// <summary>
    /// Gets the item the page shows.
    /// </summary>
    public object? Item { get; } = item;

    /// <summary>
    /// Gets the control showing the page.
    /// </summary>
    public FrameworkElement Container { get; } = container;
}
