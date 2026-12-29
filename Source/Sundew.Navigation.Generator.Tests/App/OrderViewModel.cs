// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OrderViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

using System;
using System.Threading;
using System.Threading.Tasks;

[Route("order", View = typeof(OrderPage), Caching = RouteCaching.Never)]
public sealed partial class OrderViewModel(OrderParameters parameters, IOrderService orders, INavigationScope scope, INavigator navigator, IServiceProvider services, IOptionalService? optional, int pageSize = 20)
    : IRoutable<OrderParameters>, INavigationAware
{
    public OrderParameters Parameters { get; } = parameters;

    public string Title { get; } = orders.GetTitle(parameters.OrderId);

    public INavigationScope Scope { get; } = scope;

    public INavigator Navigator { get; } = navigator;

    public IServiceProvider Services { get; } = services;

    public IOptionalService? Optional { get; } = optional;

    public int PageSize { get; } = pageSize;

    [Persist]
    public int SelectedTab { get; set; }

    [Persist]
    public OrderLinesViewModel Lines { get; } = new();

    public NavigationContext? Context { get; private set; }

    public ValueTask<bool> CanLeaveAsync(NavigationRequest request, CancellationToken cancellationToken) => ValueTask.FromResult(true);

    public void OnNavigatedTo(NavigationContext context) => this.Context = context;

    public void OnNavigatedFrom(NavigationContext context)
    {
    }
}
