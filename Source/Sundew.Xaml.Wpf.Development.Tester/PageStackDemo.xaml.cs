// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageStackDemo.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tester;

using System.Windows;
using Sundew.Xaml.Controls;

/// <summary>
/// A snapping page stack of pages of every kind it has to cope with: short ones, one taller than the window, and
/// one with a list of its own, which is where nested scroll chaining and the scroll limit feedback can be seen.
/// </summary>
public partial class PageStackDemo : Window
{
    private int pushes;

    public PageStackDemo()
    {
        this.InitializeComponent();
        var pages = DemoPage.All();
        this.PageList.ItemsSource = pages;
        this.Stack.ItemsSource = pages;
    }

    private void OnScrollLimitReached(object? sender, ScrollLimitReachedEventArgs e)
    {
        this.pushes++;
        this.LimitLabel.Text = $"at the {(e.Direction > 0 ? "end" : "start")} of the list ({this.pushes})";
    }
}
