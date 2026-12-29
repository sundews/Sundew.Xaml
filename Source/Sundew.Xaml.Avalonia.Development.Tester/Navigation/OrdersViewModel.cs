// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OrdersViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester.Navigation;

using System.Collections.Generic;
using System.Linq;
using Sundew.Navigation;

/// <summary>
/// The start page: a list whose filter is part of the history.
/// </summary>
[Route("orders")]
public sealed partial class OrdersViewModel : ViewModel, IRoutable
{
    private readonly INavigator navigator;

    public OrdersViewModel(INavigator navigator)
    {
        this.navigator = navigator;
        this.OpenCommand = new AsyncCommand(async order => await this.navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters((int)order!)));
        this.OpenWorkspaceCommand = new AsyncCommand(async () => await this.navigator.NavigateAsync<WorkspaceViewModel>());
    }

    [Persist]
    public string Filter
    {
        get;
        set
        {
            this.Set(ref field, value);
            this.Orders = Enumerable.Range(1001, 40).Where(x => x.ToString().Contains(value ?? string.Empty)).ToArray();
        }
    } = string.Empty;

    public IReadOnlyList<int> Orders
    {
        get;
        private set => this.Set(ref field, value);
    } = Enumerable.Range(1001, 40).ToArray();

    public AsyncCommand OpenCommand { get; }

    public AsyncCommand OpenWorkspaceCommand { get; }
}
