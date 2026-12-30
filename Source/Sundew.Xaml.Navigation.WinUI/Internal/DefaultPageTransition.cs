// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DefaultPageTransition.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;

/// <summary>
/// A cross fade that nobody can change, since all hosts share it.
/// </summary>
internal sealed class DefaultPageTransition : IPageTransition
{
    private readonly FadePageTransition fade = new();

    public Task StartAsync(FrameworkElement from, FrameworkElement to, bool isForward, CancellationToken cancellationToken)
    {
        return this.fade.StartAsync(from, to, isForward, cancellationToken);
    }
}
