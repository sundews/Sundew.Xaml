// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SlidePageTransition.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using Sundew.Xaml.Navigation.Internal;

/// <summary>
/// Moves the next page in from the side and pushes the one that is left out. Going back moves both the other way.
/// </summary>
public class SlidePageTransition : IPageTransition
{
    /// <summary>
    /// Gets or sets how long it takes. The default is 250 milliseconds.
    /// </summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromMilliseconds(250);

    /// <inheritdoc/>
    public async Task StartAsync(FrameworkElement from, FrameworkElement to, bool isForward, CancellationToken cancellationToken)
    {
        var distance = isForward ? from.ActualWidth : -from.ActualWidth;
        var fromPosition = new TranslateTransform();
        var toPosition = new TranslateTransform { X = distance };
        from.RenderTransform = fromPosition;
        to.RenderTransform = toPosition;
        try
        {
            using var animation = new PageAnimation(this.Duration);
            animation.Add(fromPosition, TranslateTransform.XProperty, 0, -distance);
            animation.Add(toPosition, TranslateTransform.XProperty, distance, 0);
            await animation.RunAsync(cancellationToken);
        }
        finally
        {
            from.ClearValue(UIElement.RenderTransformProperty);
            to.ClearValue(UIElement.RenderTransformProperty);
        }
    }
}
