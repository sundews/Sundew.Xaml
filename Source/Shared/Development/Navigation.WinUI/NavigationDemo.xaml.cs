// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationDemo.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Development.Navigation;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls;
using Sundew.Navigation;
using Sundew.Xaml.Navigation;

/// <summary>
/// An app of its own inside the tester. Its history is saved when it goes away or to the background, and is there again when it is opened the next time.
/// </summary>
public sealed partial class NavigationDemo : UserControl
{
    public NavigationDemo()
        : this(new FileNavigationStore(Path.Combine(
            GetDataFolder(),
            typeof(NavigationDemo).Assembly.GetName().Name!,
            "navigation.json")))
    {
    }

    public NavigationDemo(INavigationStore store, int? cacheCapacity = null)
    {
        this.Session = NavigationBuilder.Create(new ServiceProvider())
            .AddGeneratedRoutes()
            .AddGeneratedViews()
            .WithCacheCapacity(cacheCapacity ?? PageCache.PlatformDefault)
            .WithStore(store)
            .WithDialogPresenter(new DemoDialogPresenter(() => this.UseOverlay.IsChecked == true))
            .Build();
        this.InitializeComponent();
        this.GoBack.Click += async (_, _) => await this.Session.GoBackAsync();
        this.GoForward.Click += async (_, _) => await this.Navigator.GoForwardAsync();
        this.TransitionSelector.SelectionChanged += (_, _) => this.UseTransition();
        this.Capacity.Value = this.Navigator.Cache.Capacity;
        this.Capacity.ValueChanged += (_, e) => this.Navigator.Cache.Capacity = double.IsNaN(e.NewValue) ? 0 : (int)e.NewValue;
        this.Session.PropertyChanged += (_, _) => this.ShowHistory();
        this.Restoring = this.Session.RestoreAsync<OrdersViewModel>().AsTask();
    }

    public NavigationSession Session { get; }

    public INavigator Navigator => this.Session.Navigator;

    internal Task<RestoreResult> Restoring { get; }

    internal NavigationHost NavigationHost => this.Host;

    private static string GetDataFolder()
    {
        if (OperatingSystem.IsBrowser())
        {
            // The only place where files outlive the page there.
            return Windows.Storage.ApplicationData.Current.LocalFolder.Path;
        }

        return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);
    }

    private void UseTransition()
    {
        switch (this.TransitionSelector.SelectedIndex)
        {
            case 0:
                this.Host.ClearValue(NavigationHost.PageTransitionProperty);
                break;
            case 1:
                this.Host.PageTransition = new SlidePageTransition();
                break;
            default:
                this.Host.PageTransition = null;
                break;
        }
    }

    private void ShowHistory()
    {
        this.History.Text = string.Join(
            Environment.NewLine,
            this.Navigator.BackStack.Select(x => "    " + x.Id)
                .Append("▶ " + this.Navigator.Current?.Id)
                .Concat(this.Navigator.ForwardStack.Select(x => "    " + x.Id))
                .TakeLast(8));
    }
}
