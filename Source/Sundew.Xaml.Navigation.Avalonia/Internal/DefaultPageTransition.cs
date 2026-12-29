// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DefaultPageTransition.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;

/// <summary>
/// A cross fade that nobody can change, since all hosts share it.
/// </summary>
internal sealed class DefaultPageTransition : IPageTransition
{
    private readonly CrossFade crossFade = new(TimeSpan.FromMilliseconds(125));

    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        return this.crossFade.Start(from, to, cancellationToken);
    }
}
