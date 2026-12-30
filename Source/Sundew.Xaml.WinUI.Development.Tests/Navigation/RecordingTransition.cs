// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RecordingTransition.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.WinUI.Development.Tests.Navigation;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Sundew.Xaml.Navigation;
using Windows.Foundation;

/// <summary>
/// Runs until it is told to end, and remembers what it was told.
/// </summary>
public sealed class RecordingTransition : IPageTransition
{
    private TaskCompletionSource completion = new();

    public List<bool> Directions { get; } = new();

    public List<Size> Sizes { get; } = new();

    public int Cancelled { get; private set; }

    public async Task StartAsync(FrameworkElement from, FrameworkElement to, bool isForward, CancellationToken cancellationToken)
    {
        this.Directions.Add(isForward);
        this.Sizes.Add(new Size(from.ActualWidth, from.ActualHeight));
        this.Sizes.Add(new Size(to.ActualWidth, to.ActualHeight));
        this.completion = new TaskCompletionSource();
        await using var registration = cancellationToken.Register(() =>
        {
            this.Cancelled++;
            this.completion.TrySetCanceled(cancellationToken);
        });
        await this.completion.Task;
    }

    public Task End()
    {
        this.completion.TrySetResult();
        return UI.Idle();
    }
}
