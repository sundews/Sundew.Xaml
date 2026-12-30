// --------------------------------------------------------------------------------------------------------------------
// <copyright file="App.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tester;

using System;
using System.Windows;

/// <summary>
/// Interaction logic for App.xaml.
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// Opens the navigation demo alone, so that it can be looked at and driven as the app it is.
    /// </summary>
    private const string NavigationOption = "--navigation";

    /// <inheritdoc/>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        this.MainWindow = Array.IndexOf(e.Args, NavigationOption) >= 0
            ? Tester.MainWindow.CreateNavigationWindow()
            : new MainWindow();
        this.MainWindow.Show();
    }
}
