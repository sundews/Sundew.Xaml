// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationFixture.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tests.Navigation;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using Sundew.Navigation;
using Sundew.Xaml.Avalonia.Development.Tester.Navigation;
using Sundew.Xaml.Development.Navigation;
using Sundew.Xaml.Development.Tests.Navigation;
using Sundew.Xaml.Navigation;

/// <summary>
/// The demo's pages in a host of a window.
/// </summary>
public sealed class NavigationFixture : IDisposable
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
        fixture.Open();
        return fixture;
    }

    public static T Named<T>(Visual root, string name)
        where T : Control
        => root.GetVisualDescendants().OfType<T>().Single(x => x.Name == name);

    public static void Click(Button button)
    {
        button.IsEffectivelyEnabled.Should().BeTrue();
        button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        button.Command?.Execute(button.CommandParameter);
        Dispatcher.UIThread.RunJobs();
    }

    public void Open()
    {
        this.Window.Show();
        Dispatcher.UIThread.RunJobs();
    }

    public Window CreateWindow(Control content)
    {
        var window = new Window { Width = 600, Height = 700, Title = "Owner", Content = content };
        this.windows.Add(window);
        return window;
    }

    public async Task<OrderViewModel> OpenOrder(int orderId)
    {
        (await this.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(orderId))).Should().BeOfType<NavigationResult.Navigated>();
        Dispatcher.UIThread.RunJobs();
        return (OrderViewModel)this.Navigator.CurrentPage!.ViewModel;
    }

    public T View<T>()
        where T : Control
        => this.Host.GetVisualDescendants().OfType<T>().Single();

    public IReadOnlyList<UserControl> Views() => this.Host.GetVisualDescendants().OfType<UserControl>().ToArray();

    public void PressBack(Window? window = null)
    {
        (window ?? this.Window).KeyPress(Key.Left, RawInputModifiers.Alt, PhysicalKey.ArrowLeft, null);
        Dispatcher.UIThread.RunJobs();
    }

    public void Press(Window window, Key key, PhysicalKey physicalKey)
    {
        window.KeyPress(key, RawInputModifiers.None, physicalKey, null);
        Dispatcher.UIThread.RunJobs();
    }

    public void Dispose()
    {
        foreach (var window in this.windows)
        {
            window.Close();
        }

        Dispatcher.UIThread.RunJobs();
        this.Session.Dispose();
    }
}
