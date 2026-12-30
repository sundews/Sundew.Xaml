// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WorkspaceView.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Development.Navigation;

using System.ComponentModel;
using Microsoft.Maui.Controls;

/// <summary>
/// Two navigators in tabs. MAUI only has tabs that are pages, so these are buttons.
/// </summary>
public partial class WorkspaceView : ContentView
{
    private WorkspaceViewModel? viewModel;

    public WorkspaceView()
    {
        this.InitializeComponent();
        this.FirstTab.Clicked += (_, _) => this.viewModel?.SelectedTab = 0;
        this.SecondTab.Clicked += (_, _) => this.viewModel?.SelectedTab = 1;
    }

    /// <inheritdoc/>
    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        this.viewModel?.PropertyChanged -= this.OnViewModelPropertyChanged;
        this.viewModel = this.BindingContext as WorkspaceViewModel;
        this.viewModel?.PropertyChanged += this.OnViewModelPropertyChanged;
        this.ShowTab();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        this.ShowTab();
    }

    private void ShowTab()
    {
        this.FirstHost.IsVisible = this.viewModel?.SelectedTab != 1;
        this.SecondHost.IsVisible = this.viewModel?.SelectedTab == 1;
        this.FirstTab.FontAttributes = this.FirstHost.IsVisible ? FontAttributes.Bold : FontAttributes.None;
        this.SecondTab.FontAttributes = this.SecondHost.IsVisible ? FontAttributes.Bold : FontAttributes.None;
    }
}
