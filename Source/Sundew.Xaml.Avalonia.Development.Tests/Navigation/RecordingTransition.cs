// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RecordingTransition.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tests.Navigation;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using global::Avalonia;
using global::Avalonia.Animation;

/// <summary>
/// Runs until it is told to end, and remembers what it was told.
/// </summary>
public sealed class RecordingTransition : IPageTransition
{
    private TaskCompletionSource completion = new();

    public List<bool> Directions { get; } = new();

    public List<Size> Sizes { get; } = new();

    public int Cancelled { get; private set; }

    public async Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        this.Directions.Add(forward);
        this.Sizes.Add(from!.Bounds.Size);
        this.Sizes.Add(to!.Bounds.Size);
        this.completion = new TaskCompletionSource();
        await using var registration = cancellationToken.Register(() =>
        {
            this.Cancelled++;
            this.completion.TrySetCanceled(cancellationToken);
        });
        await this.completion.Task;
    }

    public void End()
    {
        this.completion.TrySetResult();
    }
}
