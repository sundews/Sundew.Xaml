// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MainView.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.WinUI.Development.Tester;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Sundew.Xaml.Development;
using Sundew.Xaml.Development.Navigation;

public partial class MainView : UserControl
{
    private PageStackDemo? pageStackDemo;
    private NavigationDemo? navigationDemo;

    public MainView()
    {
        this.InitializeComponent();
        this.RuntimeLabel.Text = RuntimeName;
        this.Loaded += this.ShowRuntime;
        this.PageStackToggle.Checked += (_, _) => this.ShowPageStack(true);
        this.PageStackToggle.Unchecked += (_, _) => this.ShowPageStack(false);
        this.NavigationToggle.Checked += (_, _) => this.ShowNavigation(true);
        this.NavigationToggle.Unchecked += (_, _) => this.ShowNavigation(false);
    }

    /// <summary>
    /// Gets the toggle that asks for the subtitle overlay, which the window that can host one answers.
    /// </summary>
    internal CheckBox OverlayToggle => this.SubtitleOverlayToggle;

    /// <summary>
    /// Gets the button that asks for the full window, which the window hosting this sheet answers.
    /// </summary>
    internal Button FullWindowOpener => this.FullWindowButton;

    /// <summary>
    /// Shows the page stack demo in place of the sheet, or the sheet again. The demo is made the first time it is
    /// asked for and kept, so that it is on the page it was left on when it is shown again.
    /// </summary>
    private void ShowPageStack(bool show)
    {
        if (show)
        {
            this.NavigationToggle.IsChecked = false;
        }

        if (show && this.pageStackDemo is null)
        {
            this.pageStackDemo = new PageStackDemo();
            Grid.SetRow(this.pageStackDemo, 1);
            this.ContentGrid.Children.Add(this.pageStackDemo);
        }

        if (this.pageStackDemo is not null)
        {
            this.pageStackDemo.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        }

        this.ExamplesView.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>
    /// Shows the navigation demo in place of the sheet, or the sheet again. The demo saves its history when it goes
    /// away and reads it when it is made, so it is made anew each time, as an app that is started again.
    /// </summary>
    private void ShowNavigation(bool show)
    {
        if (show)
        {
            this.PageStackToggle.IsChecked = false;
            this.navigationDemo = new NavigationDemo();
            Grid.SetRow(this.navigationDemo, 1);
            this.ContentGrid.Children.Add(this.navigationDemo);
        }
        else if (this.navigationDemo is not null)
        {
            this.ContentGrid.Children.Remove(this.navigationDemo);
            this.navigationDemo = null;
        }

        this.ExamplesView.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>
    /// Shows how this head is running and how long it took to get here. The time is settled on the way in, the
    /// sheet being up being exactly what was being waited for.
    /// </summary>
    private void ShowRuntime(object sender, RoutedEventArgs e)
    {
        StartupClock.Loaded();
        this.RuntimeLabel.Text = RuntimeName + " · " + StartupClock.Describe();
    }

    /// <summary>
    /// Gets how this head is running. NativeAOT is the one case where the runtime cannot compile code as it goes, which
    /// is what tells it apart from a JIT run of the very same build. A browser head is neither: it is called out by
    /// name rather than reported as ahead of time, which it is not.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage(
        "SingleFile",
        "IL3000:Avoid accessing Assembly file path when publishing as a single file",
        Justification = "The empty location is what is being asked about, so the warning is the answer.")]
    private static string RuntimeName
    {
        get
        {
            if (OperatingSystem.IsBrowser())
            {
                return "wasm";
            }

            return typeof(object).Assembly.Location.Length == 0 ? "Native AOT" : "JIT";
        }
    }
}
