// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationFixture.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.WinUI.Development.Tests.Navigation;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;
using Sundew.Xaml.Development.Tests.Navigation;
using Sundew.Xaml.Navigation;
using Windows.Graphics;
using Windows.System;

/// <summary>
/// The demo's pages in a host of a window.
/// </summary>
public sealed class NavigationFixture : IAsyncDisposable
{
    private readonly List<Window> windows = new();

    private NavigationFixture(NavigationSession session, DialogPresenter presenter)
    {
        this.Session = session;
        this.Presenter = presenter;
        this.Host = new NavigationHost { Navigator = session.Navigator, PageTransition = null };
        this.Window = this.CreateWindow(this.Host);
    }

    public NavigationSession Session { get; }

    public DialogPresenter Presenter { get; }

    public INavigator Navigator => this.Session.Navigator;

    public NavigationHost Host { get; }

    public Window Window { get; }

    public static NavigationSession CreateSession(MemoryStore? store = null, int cacheCapacity = 10, DialogPresenter? presenter = null, Action<NavigationBuilder>? configure = null)
    {
        var builder = NavigationBuilder.Create(new ServiceProvider())
            .AddGeneratedRoutes()
            .AddGeneratedViews()
            .WithCacheCapacity(cacheCapacity)
            .WithDialogPresenter(presenter ?? new RecordingDialogPresenter());
        configure?.Invoke(builder);
        return (store == null ? builder : builder.WithStore(store)).Build();
    }

    public static async Task<NavigationFixture> Show(MemoryStore? store = null, int cacheCapacity = 10, DialogPresenter? presenter = null, Action<NavigationBuilder>? configure = null)
    {
        presenter ??= new RecordingDialogPresenter();
        var fixture = new NavigationFixture(CreateSession(store, cacheCapacity, presenter, configure), presenter);
        await fixture.Session.RestoreAsync<OrdersViewModel>();
        await Open(fixture.Window);
        return fixture;
    }

    public static async Task Open(Window window)
    {
        window.Activate();
        await UI.Until(() => window.Content is not FrameworkElement { IsLoaded: false });
    }

    public static async Task Close(Window window)
    {
        window.Close();
        await UI.Idle();
    }

    public static IEnumerable<FrameworkElement> Descendants(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement element)
            {
                yield return element;
            }

            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
    }

    public static T Named<T>(DependencyObject root, string name)
        where T : FrameworkElement
        => Descendants(root).OfType<T>().Single(x => x.Name == name);

    public static async Task Click(Button button)
    {
        button.IsEnabled.Should().BeTrue();
        ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)!).Invoke();
        await UI.Idle();
    }

    public static string? FocusedName(FrameworkElement element)
    {
        var focused = FocusManager.GetFocusedElement(element.XamlRoot!) as FrameworkElement;
        return focused?.Name is { Length: > 0 } name ? name : focused?.GetType().Name;
    }

    public Window CreateWindow(UIElement content)
    {
        var window = new Window { Title = "Owner", Content = content };
        window.AppWindow.Resize(new SizeInt32(900, 1000));
        this.windows.Add(window);
        window.Closed += (_, _) => this.windows.Remove(window);
        return window;
    }

    public async Task<OrderViewModel> OpenOrder(int orderId)
    {
        (await this.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(orderId))).Should().BeOfType<NavigationResult.Navigated>();
        await UI.Idle();
        return (OrderViewModel)this.Navigator.CurrentPage!.ViewModel;
    }

    public T View<T>()
        where T : FrameworkElement
        => Descendants(this.Host).OfType<T>().Single();

    /// <summary>
    /// Gets the pages in the host, those on their way in and out included.
    /// </summary>
    /// <returns>The pages.</returns>
    public IReadOnlyList<UserControl> Views() => this.Host.Children.Select(x => (UserControl)((UserControl)x).Content).ToArray();

    public Task PressBack() => Input.Press(this.Window, VirtualKey.Left, true);

    /// <summary>
    /// Gets the dialogs, the newest first.
    /// </summary>
    /// <param name="window">The window that shows them, unless it is the first.</param>
    /// <returns>What contains them.</returns>
    public IReadOnlyList<FrameworkElement> Dialogs(Window? window = null)
    {
#if SUNDEW_WINUI
        if (this.Presenter is RecordingDialogPresenter { Windows: { } dialogWindows })
        {
            return dialogWindows.Select(x => (FrameworkElement)x.Content).Reverse().ToArray();
        }
#endif
        var xamlRoot = this.windows.Contains(window ?? this.Window) ? (window ?? this.Window).Content?.XamlRoot : null;
        return xamlRoot == null ? [] : VisualTreeHelper.GetOpenPopupsForXamlRoot(xamlRoot).Select(x => (FrameworkElement)x.Child).ToArray();
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var window in this.windows.ToArray())
        {
            window.Close();
        }

        await UI.Idle();
        this.Session.Dispose();
    }
}
