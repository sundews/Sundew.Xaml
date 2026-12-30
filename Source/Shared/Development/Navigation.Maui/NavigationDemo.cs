// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationDemo.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Development.Navigation;

using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using Sundew.Navigation;
using Sundew.Xaml.Navigation;

/// <summary>
/// An app of its own inside the tester. Its history is saved when it goes away or to the background, and is there again when it is opened the next time.
/// The bar has forward and settings, back is the platform's.
/// </summary>
public sealed partial class NavigationDemo : NavigationHostPage
{
    private readonly Action? close;

    public NavigationDemo(Action? close = null)
        : this(new FileNavigationStore(Path.Combine(FileSystem.AppDataDirectory, "navigation.json")), null, close)
    {
    }

    public NavigationDemo(INavigationStore store, int? cacheCapacity = null, Action? close = null)
    {
        this.close = close;
        this.Title = "Navigation";
        this.Session = NavigationBuilder.Create(new ServiceProvider())
            .AddGeneratedRoutes()
            .AddGeneratedViews()
            .WithCacheCapacity(cacheCapacity ?? PageCache.PlatformDefault)
            .WithStore(store)
            .WithDialogPresenter(new OverlayDialogPresenter())
            .Build();
        this.Navigator = this.Session.Navigator;
        this.ToolbarItems.Add(new ToolbarItem("Forward", null, async () => await this.Session.Navigator.GoForwardAsync()));
        this.ToolbarItems.Add(new ToolbarItem("Animate or not", null, () => this.IsAnimated = !this.IsAnimated, ToolbarItemOrder.Secondary));
        this.ToolbarItems.Add(new ToolbarItem("Keep no pages", null, () => this.Session.Navigator.Cache.Capacity = 0, ToolbarItemOrder.Secondary));
        this.ToolbarItems.Add(new ToolbarItem("Keep 10 pages", null, () => this.Session.Navigator.Cache.Capacity = 10, ToolbarItemOrder.Secondary));
        if (close != null)
        {
            this.ToolbarItems.Add(new ToolbarItem("Close the demo", null, close, ToolbarItemOrder.Secondary));
        }

        this.Restoring = this.Session.RestoreAsync<OrdersViewModel>().AsTask();
    }

    public NavigationSession Session { get; }

    internal Task<RestoreResult> Restoring { get; }
}
