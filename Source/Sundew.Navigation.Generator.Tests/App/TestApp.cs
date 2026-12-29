// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestApp.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

using System;
using System.Threading.Tasks;
using Sundew.Navigation.Tests.App;

/// <summary>
/// An app that is set up with what was generated for this assembly.
/// </summary>
public sealed class TestApp
{
    public TestApp(MemoryStore? store = null, Func<NavigationBuilder, NavigationBuilder>? configure = null)
    {
        this.Store = store ?? new MemoryStore();
        var builder = NavigationBuilder.Create(this.Services)
            .AddGeneratedRoutes()
            .AddGeneratedViews()
            .AddRoute("hand-written", new HandWrittenOrderParameters(0), static (parameters, _, _) => new HandWrittenOrderViewModel(parameters))
            .UseFactory(_ => new CustomViewModel("custom"))
            .WithCacheCapacity(0)
            .WithStore(this.Store);
        this.Session = (configure?.Invoke(builder) ?? builder).Build();
    }

    public MemoryStore Store { get; }

    public Services Services { get; } = new();

    public NavigationSession Session { get; }

    public INavigator Navigator => this.Session.Navigator;

    public string Entry => this.Navigator.Current!.Id.ToString();

    public TViewModel Page<TViewModel>() => (TViewModel)this.Navigator.CurrentPage!.ViewModel;

    public async Task<TestApp> Restart()
    {
        await this.Session.SaveAsync();
        var app = new TestApp(this.Store);
        var result = await app.Session.RestoreAsync<OrdersViewModel>();
        return result is RestoreResult.Restored ? app : throw new InvalidOperationException($"The session was not restored: {result}");
    }
}
