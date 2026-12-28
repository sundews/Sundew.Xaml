// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationApp.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests.App;

using System;
using System.Linq;
using System.Threading.Tasks;

/// <summary>
/// A small app to navigate in. Starting a second one with the same store is what a user sees after the app was killed.
/// </summary>
public sealed class NavigationApp : IServiceProvider
{
    public NavigationApp(int cacheCapacity, MemoryStore? store = null, Func<NavigationBuilder, NavigationBuilder>? configure = null)
    {
        this.Store = store ?? new MemoryStore();
        var builder = NavigationBuilder.Create(this)
            .AddRoute("orders", static (scope, _) => new OrdersViewModel(scope))
            .AddRoute("order", new OrderParameters(0), static (parameters, scope, _) => new OrderViewModel(parameters, scope))
            .AddRoute("color-picker", new PickedColor("none"), static (parameters, scope, _) => new ColorPickerViewModel(parameters, scope))
            .AddRoute("shell", static (scope, _) => new ShellViewModel(scope))
            .AddRoute("failing", static (_, _) => new FailingViewModel())
            .WithCacheCapacity(cacheCapacity)
            .WithStore(this.Store)
            .WithDialogPresenter(this.Dialogs);
        this.Session = (configure?.Invoke(builder) ?? builder).Build();
    }

    public MemoryStore Store { get; }

    public DialogPresenter Dialogs { get; } = new();

    public NavigationSession Session { get; }

    public INavigator Navigator => this.Session.Navigator;

    public static string Describe(INavigator navigator)
    {
        return string.Join(
            " ",
            navigator.BackStack.Select(x => x.Id.ToString()).Append($"[{navigator.Current?.Id}]").Concat(navigator.ForwardStack.Select(x => x.Id.ToString())));
    }

    public TViewModel Page<TViewModel>() => (TViewModel)this.Navigator.CurrentPage!.ViewModel;

    public async Task<OrderViewModel> OpenOrder(int orderId, NavigationOptions options = default)
    {
        await this.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(orderId), options);
        return this.Page<OrderViewModel>();
    }

    public async Task<OrdersViewModel> OpenOrders(NavigationOptions options = default)
    {
        await this.Navigator.NavigateAsync<OrdersViewModel>(options);
        return this.Page<OrdersViewModel>();
    }

    public async Task<NavigationApp> Restart(int cacheCapacity)
    {
        await this.Session.SaveAsync();
        var app = new NavigationApp(cacheCapacity, this.Store);
        await app.Session.RestoreAsync<OrdersViewModel>();
        return app;
    }

    public object? GetService(Type serviceType) => null;
}
