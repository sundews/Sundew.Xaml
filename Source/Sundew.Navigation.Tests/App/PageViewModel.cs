// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests.App;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Records what happens to a view model, and lets a test decide whether it can be left.
/// </summary>
public abstract class PageViewModel(INavigationScope scope) : INavigationAware, IDisposable
{
    public INavigationScope Scope { get; } = scope;

    public List<NavigationContext> To { get; } = new();

    public List<NavigationContext> From { get; } = new();

    public Func<NavigationRequest, CancellationToken, ValueTask<bool>> CanLeave { get; set; } = (_, _) => ValueTask.FromResult(true);

    public Action<NavigationContext>? WhenShown { get; set; }

    public Action<NavigationContext>? WhenLeft { get; set; }

    public bool IsDisposed { get; private set; }

    public ValueTask<bool> CanLeaveAsync(NavigationRequest request, CancellationToken cancellationToken) => this.CanLeave(request, cancellationToken);

    public void OnNavigatedTo(NavigationContext context)
    {
        this.To.Add(context);
        this.WhenShown?.Invoke(context);
    }

    public void OnNavigatedFrom(NavigationContext context)
    {
        this.From.Add(context);
        this.WhenLeft?.Invoke(context);
    }

    public void Dispose() => this.IsDisposed = true;
}
