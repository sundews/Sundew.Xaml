// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageAnimation.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;

/// <summary>
/// Animates a few values at the same time. They are back to what they were when it is disposed.
/// </summary>
internal sealed partial class PageAnimation : IDisposable
{
    private readonly Storyboard storyboard = new();
    private readonly TimeSpan duration;

    public PageAnimation(TimeSpan duration)
    {
        this.duration = duration;
    }

    public void Add(DependencyObject target, string property, double from, double to)
    {
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = new Duration(this.duration),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        this.storyboard.Children.Add(animation);
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource();
        this.storyboard.Completed += (_, _) => completion.TrySetResult();
        await using var registration = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
        this.storyboard.Begin();
        await completion.Task;
    }

    public void Dispose()
    {
        this.storyboard.Stop();
    }
}
