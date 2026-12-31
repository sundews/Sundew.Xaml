// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WebApp.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Development.Tests;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;

/// <summary>
/// The app of the tester without its components, in a tab of a browser.
/// </summary>
public sealed class WebApp : ILogger<BrowserHistory>
{
    public WebApp(string address = "", BrowserTab? tab = null, BrowserStorage storage = BrowserStorage.Session)
    {
        this.Tab = tab ?? new BrowserTab(Browser.BaseAddress + address);
        this.Browser = new Browser(this.Tab);
        this.Session = NavigationBuilder.Create(new ServiceProvider())
            .AddGeneratedRoutes()
            .WithStore(new BrowserNavigationStore(this.Browser, storage))
            .WithDialogPresenter(new OverlayDialogPresenter())
            .Build();
        this.History = new BrowserHistory(this.Session, this.Browser, this.Browser, this.Browser, this);
        this.History.LinkFailed += (_, e) => this.FailedLinks.Add((e.Uri[Browser.BaseAddress.Length..], e.Result));
    }

    public BrowserTab Tab { get; }

    public Browser Browser { get; }

    public NavigationSession Session { get; }

    public INavigator Navigator => this.Session.Navigator;

    public BrowserHistory History { get; }

    public List<(string Uri, NavigationResult? Result)> FailedLinks { get; } = new();

    public List<string> Errors { get; } = new();

    /// <summary>
    /// Gets the pages of the navigator with the current one in brackets.
    /// </summary>
    public string Pages => string.Join(" ", this.Navigator.BackStack.Select(Describe).Append($"[{Describe(this.Navigator.Current)}]").Concat(this.Navigator.ForwardStack.Select(Describe)));

    public static async Task<WebApp> Start(string address = "", BrowserTab? tab = null)
    {
        var app = new WebApp(address, tab);
        await app.History.RestoreAsync<OrdersViewModel>();
        return app;
    }

    public TViewModel Page<TViewModel>() => (TViewModel)this.Navigator.CurrentPage!.ViewModel;

    public async Task Open(params int[] orderIds)
    {
        foreach (var orderId in orderIds)
        {
            await this.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(orderId));
        }
    }

    /// <summary>
    /// Loads the document again, or the one of the address if there is one.
    /// </summary>
    /// <param name="address">The address.</param>
    /// <returns>The new app.</returns>
    public async Task<WebApp> Reload(string? address = null)
    {
        await this.Browser.HideAsync();
        if (address != null)
        {
            this.Tab.Entries.RemoveRange(this.Tab.Position + 1, this.Tab.Entries.Count - this.Tab.Position - 1);
            this.Tab.Entries.Add((Browser.BaseAddress + address, null));
            this.Tab.Position++;
        }

        return await Start(tab: this.Tab);
    }

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        this.Errors.Add(formatter(state, exception) + " " + exception?.Message);
    }

    private static string Describe(NavigationEntry? entry) => entry == null ? string.Empty : (entry.Id with { Fragment = null }).ToString();
}
