// --------------------------------------------------------------------------------------------------------------------
// <copyright file="App.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Maui.Development.Tests.WinUI;

using System;
using Microsoft.Maui;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Hosting;
using Microsoft.UI.Xaml;

public sealed partial class App : MauiWinUIApplication
{
    private readonly Action? launched;

    public App()
        : this(null)
    {
    }

    public App(Action? launched)
    {
        this.launched = launched;
        this.UnhandledException += (_, e) =>
        {
            Console.Error.WriteLine($"Unhandled in the app: {e.Message} {e.Exception}");
            UI.Unhandled = e.Exception;
            e.Handled = true;
        };
        this.InitializeComponent();
    }

    protected override MauiApp CreateMauiApp() => MauiApp.CreateBuilder().UseMauiApp<Tests.App>().Build();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        base.OnLaunched(args);
        this.launched?.Invoke();
    }
}
