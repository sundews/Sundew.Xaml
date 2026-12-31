// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Sundew.Navigation;
using Sundew.Navigation.Blazor;
using Sundew.Navigation.Blazor.Development.Tester;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services
    .AddScoped(services => NavigationBuilder.Create(services)
        .AddGeneratedRoutes()
        .AddGeneratedViews()
        .WithStore(new BrowserNavigationStore(services.GetRequiredService<IJSRuntime>()))
        .WithDialogPresenter(new OverlayDialogPresenter())
        .Build())
    .AddScoped<BrowserHistory>();
await builder.Build().RunAsync();
