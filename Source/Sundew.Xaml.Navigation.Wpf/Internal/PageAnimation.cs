// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageAnimation.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Animation;

/// <summary>
/// Animates a few values at the same time. They are back to what they were when it is disposed.
/// </summary>
internal sealed class PageAnimation : IDisposable
{
    private readonly List<(IAnimatable Target, DependencyProperty Property, DoubleAnimation Animation)> animations = new();
    private readonly TimeSpan duration;

    public PageAnimation(TimeSpan duration)
    {
        this.duration = duration;
    }

    public void Add(IAnimatable target, DependencyProperty property, double from, double to)
    {
        var animation = new DoubleAnimation(from, to, new Duration(this.duration))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        this.animations.Add((target, property, animation));
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource();
        this.animations[^1].Animation.Completed += (_, _) => completion.TrySetResult();
        await using var registration = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
        foreach (var (target, property, animation) in this.animations)
        {
            target.BeginAnimation(property, animation);
        }

        await completion.Task;
    }

    public void Dispose()
    {
        foreach (var (target, property, _) in this.animations)
        {
            target.BeginAnimation(property, null);
        }
    }
}
