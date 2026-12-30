// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationFixture.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tests.Navigation;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using AwesomeAssertions;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;
using Sundew.Xaml.Development.Tests.Navigation;
using Sundew.Xaml.Navigation;

/// <summary>
/// The demo's pages in a host of a window.
/// </summary>
public sealed class NavigationFixture : IAsyncDisposable
{
    private readonly List<Window> windows = new();

    private NavigationFixture(NavigationSession session)
    {
        this.Session = session;
        this.Host = new NavigationHost { Navigator = session.Navigator, PageTransition = null };
        this.Window = this.CreateWindow(this.Host);
    }

    public NavigationSession Session { get; }

    public INavigator Navigator => this.Session.Navigator;

    public NavigationHost Host { get; }

    public Window Window { get; }

    public static NavigationSession CreateSession(MemoryStore? store = null, int cacheCapacity = 10, DialogPresenter? presenter = null, Action<NavigationBuilder>? configure = null)
    {
        var builder = NavigationBuilder.Create(new ServiceProvider())
            .AddGeneratedRoutes()
            .AddGeneratedViews()
            .WithCacheCapacity(cacheCapacity)
            .WithDialogPresenter(presenter ?? new WindowDialogPresenter());
        configure?.Invoke(builder);
        return (store == null ? builder : builder.WithStore(store)).Build();
    }

    public static async Task<NavigationFixture> Show(MemoryStore? store = null, int cacheCapacity = 10, DialogPresenter? presenter = null, Action<NavigationBuilder>? configure = null)
    {
        var fixture = new NavigationFixture(CreateSession(store, cacheCapacity, presenter, configure));
        await fixture.Session.RestoreAsync<OrdersViewModel>();
        await Open(fixture.Window);
        return fixture;
    }

    public static async Task Open(Window window)
    {
        window.Show();
        Input.Activate(window);
        await UI.Idle();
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

    public static string? FocusedName()
    {
        return Keyboard.FocusedElement is FrameworkElement { Name.Length: > 0 } element ? element.Name : Keyboard.FocusedElement?.GetType().Name;
    }

    /// <summary>
    /// Creates a window out of sight that does not get in the way of whoever runs the tests.
    /// </summary>
    /// <param name="content">The content.</param>
    /// <returns>The window.</returns>
    public Window CreateWindow(object content)
    {
        var window = new Window
        {
            Title = "Owner",
            Content = content,
            Width = 600,
            Height = 700,
            Left = -20000,
            Top = -20000,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
        };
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
    public IReadOnlyList<UserControl> Views()
    {
        return Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(this.Host)).Select(x => (UserControl)((Decorator)VisualTreeHelper.GetChild(this.Host, x)).Child).ToArray();
    }

    /// <summary>
    /// Gets the dialogs in windows and overlays, the newest last.
    /// </summary>
    /// <param name="window">The window that shows them, unless it is the first.</param>
    /// <returns>What contains them.</returns>
    public IReadOnlyList<FrameworkElement> Dialogs(Window? window = null)
    {
        var owner = window ?? this.Window;
        return owner.OwnedWindows.Cast<Window>().SelectMany(x => this.Dialogs(x).Prepend(x))
            .Concat(Descendants(owner).OfType<Adorner>().Where(x => x.GetType().Name == "DialogOverlay"))
            .ToArray();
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
