// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FadePageTransition.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Sundew.Xaml.Navigation.Internal;

/// <summary>
/// Fades the page that is left out and the next one in.
/// </summary>
public class FadePageTransition : IPageTransition
{
    /// <summary>
    /// Gets or sets how long it takes. The default is 125 milliseconds.
    /// </summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromMilliseconds(125);

    /// <inheritdoc/>
    public async Task StartAsync(FrameworkElement from, FrameworkElement to, bool isForward, CancellationToken cancellationToken)
    {
        using var animation = new PageAnimation(this.Duration);
        animation.Add(from, nameof(UIElement.Opacity), 1, 0);
        animation.Add(to, nameof(UIElement.Opacity), 0, 1);
        await animation.RunAsync(cancellationToken);
    }
}
