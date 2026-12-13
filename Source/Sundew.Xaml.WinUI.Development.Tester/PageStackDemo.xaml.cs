// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageStackDemo.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.WinUI.Development.Tester;

using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Sundew.Xaml.Controls;

/// <summary>
/// Shows the page stack: pages of mixed heights, one taller than the window and one holding a list, with a list of
/// the pages on the side that follows the stack and scrolls it, and switches for nested scroll chaining and for pages
/// that fill the viewport.
/// </summary>
public sealed partial class PageStackDemo : UserControl
{
    public PageStackDemo()
    {
        this.InitializeComponent();

        // Set before the bindings are initialized on loading, so that the side list has items to select from when
        // the page the stack is on is first pushed to it.
        var pages = PageStackDemoPage.CreatePages();
        this.Stack.ItemsSource = pages;
        this.PageList.ItemsSource = pages.Select(page => page.Title).ToList();

        this.ChainingToggle.IsChecked = this.Stack.IsNestedScrollChainingEnabled;
        this.ChainingToggle.Checked += (_, _) => this.Stack.IsNestedScrollChainingEnabled = true;
        this.ChainingToggle.Unchecked += (_, _) => this.Stack.IsNestedScrollChainingEnabled = false;
        this.FillToggle.IsChecked = this.Stack.FillViewport;
        this.FillToggle.Checked += (_, _) => this.Stack.FillViewport = true;
        this.FillToggle.Unchecked += (_, _) => this.Stack.FillViewport = false;

        this.Stack.ScrollLimitReached += (_, e) =>
            this.StatusText.Text = e.Direction > 0 ? "The list is at its end." : "The list is at its start.";
        this.Stack.RegisterPropertyChangedCallback(PageStack.ActiveIndexProperty, (_, _) => this.ShowPage());
        this.ShowPage();
    }

    private void ShowPage()
    {
        this.StatusText.Text = string.Format(CultureInfo.InvariantCulture, "Page {0} of {1}", this.Stack.ActiveIndex + 1, this.PageList.Items.Count);
    }
}
