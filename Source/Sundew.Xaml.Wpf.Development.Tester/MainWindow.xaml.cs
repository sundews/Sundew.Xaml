// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MainWindow.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tester;

using System;
using System.Windows;
using System.Windows.Data;
using System.Windows.Threading;
using Sundew.Xaml.Controls.Overlays;
using Sundew.Xaml.Wpf.Development.Tester.Navigation;

public partial class MainWindow : Window
{
    private SubtitleOverlay? overlay;
    private DispatcherTimer? animationTimer;
    private FullWindowDemo? fullWindow;
    private PageStackDemo? pageStackDemo;
    private Window? navigationWindow;

    public MainWindow()
    {
        this.InitializeComponent();

        // One such window at a time, brought forward again rather than stacked up, since it is the window itself
        // that is being looked at.
        this.View.FullWindowButton.Click += (_, _) => this.ShowFullWindow();
        this.Closed += (_, _) => this.fullWindow?.Close();
        this.View.PageStackButton.Click += (_, _) => this.ShowPageStack();
        this.Closed += (_, _) => this.pageStackDemo?.Close();
        this.View.NavigationButton.Click += (_, _) => this.ShowNavigation();
        this.Closed += (_, _) => this.navigationWindow?.Close();

        // The overlay is a window of its own, always on top, so it sits over whatever else is being compared.
        // That is the point of it, and a nuisance when the border is what is being looked at, so it is off until
        // asked for and goes away again when it is not.
        this.View.SubtitleOverlayToggle.Checked += (_, _) => this.ShowOverlay();
        this.View.SubtitleOverlayToggle.Unchecked += (_, _) => this.HideOverlay();
        this.Closed += (_, _) => this.HideOverlay();
    }

    /// <summary>
    /// Creates the window of the navigation demo.
    /// </summary>
    /// <returns>The window.</returns>
    public static Window CreateNavigationWindow()
    {
        return new Window { Title = "Navigation", Width = 700, Height = 860, Content = new NavigationDemo() };
    }

    private void ShowFullWindow()
    {
        if (this.fullWindow != null)
        {
            this.fullWindow.Activate();
            return;
        }

        this.fullWindow = new FullWindowDemo();
        this.fullWindow.Closed += (_, _) => this.fullWindow = null;
        this.fullWindow.Show();
    }

    private void ShowPageStack()
    {
        if (this.pageStackDemo != null)
        {
            this.pageStackDemo.Activate();
            return;
        }

        this.pageStackDemo = new PageStackDemo();
        this.pageStackDemo.Closed += (_, _) => this.pageStackDemo = null;
        this.pageStackDemo.Show();
    }

    /// <summary>
    /// Shows the navigation demo. It saves its history when its window is closed and reads it when it is made, so it is
    /// made anew each time, as an app that is started again.
    /// </summary>
    private void ShowNavigation()
    {
        if (this.navigationWindow != null)
        {
            this.navigationWindow.Activate();
            return;
        }

        this.navigationWindow = CreateNavigationWindow();
        this.navigationWindow.Closed += (_, _) => this.navigationWindow = null;
        this.navigationWindow.Show();
    }

    private void ShowOverlay()
    {
        if (this.overlay != null)
        {
            return;
        }

        this.overlay = new SubtitleOverlay(this)
        {
            DataContext = new SubtitleDemo(),
            IsSizeAnimationEnabled = true,
            CornerRadius = new CornerRadius(64),
            FontSize = 64,
            Padding = new Thickness(24, 32, 24, 32),
        };

        this.overlay.SetBinding(SubtitleOverlay.SubtitleProperty, new Binding(nameof(SubtitleDemo.CurrentText)));
        this.overlay.Show();
        this.animationTimer = new DispatcherTimer(
            TimeSpan.FromSeconds(9),
            DispatcherPriority.DataBind,
            (_, _) => this.overlay.IsSizeAnimationEnabled = !this.overlay.IsSizeAnimationEnabled,
            Dispatcher.CurrentDispatcher);
    }

    private void HideOverlay()
    {
        this.animationTimer?.Stop();
        this.animationTimer = null;
        this.overlay?.Close();
        this.overlay = null;
    }
}
