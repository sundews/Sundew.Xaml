// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationFixture.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Maui.Development.Tests.Navigation;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;
using Sundew.Xaml.Development.Tests.Navigation;
using Sundew.Xaml.Navigation;
using Sundew.Xaml.WinUI.Development.Tests;
using Windows.System;

/// <summary>
/// The demo's pages in a host of a window.
/// </summary>
public sealed class NavigationFixture : IAsyncDisposable
{
    private readonly List<Window> windows = new();

    private NavigationFixture(NavigationSession session, bool isInside)
    {
        this.Session = session;
        this.HostPage = new NavigationHostPage { Navigator = isInside ? null : session.Navigator, IsAnimated = false };
        this.Host = new NavigationHost { Navigator = isInside ? session.Navigator : null, IsAnimated = false };
        this.Window = this.CreateWindow(isInside ? new ContentPage { Content = this.Host } : this.HostPage);
    }

    public NavigationSession Session { get; }

    public INavigator Navigator => this.Session.Navigator;

    /// <summary>
    /// Gets the host that is the page of the window, unless <see cref="Host"/> is in one.
    /// </summary>
    public NavigationHostPage HostPage { get; }

    public NavigationHost Host { get; }

    public Window Window { get; }

    public IReadOnlyList<Page> Stack => this.HostPage.Navigation.NavigationStack;

    public static NavigationSession CreateSession(MemoryStore? store = null, int cacheCapacity = 10, Action<NavigationBuilder>? configure = null)
    {
        var builder = NavigationBuilder.Create(new ServiceProvider())
            .AddGeneratedRoutes()
            .AddGeneratedViews()
            .WithCacheCapacity(cacheCapacity)
            .WithDialogPresenter(new OverlayDialogPresenter());
        configure?.Invoke(builder);
        return (store == null ? builder : builder.WithStore(store)).Build();
    }

    public static async Task<NavigationFixture> Show(MemoryStore? store = null, int cacheCapacity = 10, bool isInside = false, Action<NavigationBuilder>? configure = null)
    {
        var fixture = new NavigationFixture(CreateSession(store, cacheCapacity, configure), isInside);
        await fixture.Session.RestoreAsync<OrdersViewModel>();
        await Open(fixture.Window);
        return fixture;
    }

    public static async Task Open(Window window)
    {
        Application.Current!.OpenWindow(window);
        await UI.Until(() => window.Page is { IsLoaded: true });
    }

    public static async Task Close(Window window)
    {
        Application.Current!.CloseWindow(window);
        await UI.Until(() => !Application.Current.Windows.Contains(window));
    }

    public static IEnumerable<Element> Descendants(Element root)
    {
        foreach (var child in ((IVisualTreeElement)root).GetVisualChildren().OfType<Element>())
        {
            yield return child;
            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
    }

    public static T Named<T>(Element root, string name)
        where T : Element
        => Descendants(root).OfType<T>().Single(x => x.StyleId == name);

    public static async Task Click(Button button)
    {
        button.IsEnabled.Should().BeTrue();
        button.SendClicked();
        await UI.Idle();
    }

    public Window CreateWindow(Page page)
    {
        var window = new Window(page) { Title = "Owner", Width = 700, Height = 900 };
        this.windows.Add(window);
        window.Destroying += (_, _) => this.windows.Remove(window);
        return window;
    }

    public async Task<OrderViewModel> OpenOrder(int orderId)
    {
        (await this.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(orderId))).Should().BeOfType<NavigationResult.Navigated>();
        await UI.Idle();
        return (OrderViewModel)this.Navigator.CurrentPage!.ViewModel;
    }

    /// <summary>
    /// Gets the view of the page on top.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <returns>The view.</returns>
    public T View<T>()
        where T : VisualElement
        => this.Host.Navigator == null
            ? this.HostPage.CurrentPage as T ?? (T)(VisualElement)((ContentPage)this.HostPage.CurrentPage).Content!
            : (T)(VisualElement)this.Views().Single();

    /// <summary>
    /// Gets the views in <see cref="Host"/>, those on their way in and out included.
    /// </summary>
    /// <returns>The views.</returns>
    public IReadOnlyList<View> Views() => this.Host.Children.Select(x => ((ContentView)x).Content!).ToArray();

    /// <summary>
    /// Gets the dialogs, the newest last.
    /// </summary>
    /// <param name="window">The window that shows them, unless it is the first.</param>
    /// <returns>What contains them.</returns>
    public IReadOnlyList<Grid> Dialogs(Window? window = null)
    {
        return (window ?? this.Window).Navigation.ModalStack.SelectMany(x => ((Grid)((ContentPage)x).Content).Children.Cast<Grid>()).ToArray();
    }

    /// <summary>
    /// Goes back as the button in the title bar does, and the one of Android.
    /// </summary>
    /// <param name="window">The window, unless it is the first.</param>
    /// <returns>Whether the app has done something about it.</returns>
    public async Task<bool> RequestBack(Window? window = null)
    {
        var isHandled = ((IWindow)(window ?? this.Window)).BackButtonClicked();
        await UI.Idle();
        return isHandled;
    }

    public Task PressBack() => this.Press(VirtualKey.Left, true);

    public Task Press(VirtualKey key, bool alt = false) => Input.Press((Microsoft.UI.Xaml.Window)this.Window.Handler!.PlatformView!, key, alt);

    public async ValueTask DisposeAsync()
    {
        foreach (var window in this.windows.ToArray())
        {
            if (window.Handler != null)
            {
                await Close(window);
            }
        }

        this.Session.Dispose();
    }
}
