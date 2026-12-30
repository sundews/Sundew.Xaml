// --------------------------------------------------------------------------------------------------------------------
// <copyright file="App.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Maui.Development.Tester;

using Microsoft.Extensions.DependencyInjection;
using Sundew.Xaml.Development.Navigation;

public partial class App : Application
{
    /// <summary>
    /// Opens with the navigation demo rather than the sheet. The demo is a preference as well as an option, so that it also comes back after Android has taken the app away.
    /// </summary>
    private const string NavigationOption = "--navigation";

    public App()
    {
        this.InitializeComponent();
    }

    /// <summary>
    /// Shows the navigation demo in place of the sheet. It takes the whole window, since its pages are those of the platform.
    /// </summary>
    public void ShowNavigation()
    {
        Preferences.Set(NavigationOption, true);
        this.Windows[0].Page = this.CreateNavigationDemo();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var showNavigation = Environment.GetCommandLineArgs().Contains(NavigationOption) || Preferences.Get(NavigationOption, false);

        // Without this the Windows head comes up with no title at all, which the launcher tiles windows by.
        return new Window(showNavigation ? this.CreateNavigationDemo() : new MainPage()) { Title = "Sundew.Xaml MAUI Tester" };
    }

    private NavigationDemo CreateNavigationDemo()
    {
        return new NavigationDemo(() =>
        {
            Preferences.Remove(NavigationOption);
            this.Windows[0].Page = new MainPage();
        });
    }
}
