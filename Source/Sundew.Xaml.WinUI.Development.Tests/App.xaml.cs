// --------------------------------------------------------------------------------------------------------------------
// <copyright file="App.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.WinUI.Development.Tests;

using System;
using Microsoft.UI.Xaml;

/// <summary>
/// The app the tests run in.
/// </summary>
public sealed partial class App : Application
{
    private readonly Action? launched;
    private Window? window;

    public App()
        : this(null)
    {
    }

    public App(Action? launched)
    {
        this.launched = launched;
        this.UnhandledException += (_, e) => Console.Error.WriteLine($"Unhandled in the app: {e.Message} {e.Exception}");
        this.InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        // Keeps the app going between the tests, which close their windows.
        this.window = new Window { Title = "Sundew.Xaml tests" };
        this.window.AppWindow.Resize(new Windows.Graphics.SizeInt32(300, 100));
        this.window.Activate();
        this.launched?.Invoke();
    }
}
