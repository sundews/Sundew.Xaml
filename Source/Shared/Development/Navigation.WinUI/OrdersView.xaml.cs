// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OrdersView.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Development.Navigation;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

public sealed partial class OrdersView : UserControl
{
    public OrdersView()
    {
        this.InitializeComponent();
    }

    public OrdersViewModel ViewModel => (OrdersViewModel)this.DataContext;

    private void OnOrderClick(object sender, RoutedEventArgs e)
    {
        this.ViewModel.OpenCommand.Execute(((FrameworkElement)sender).DataContext);
    }
}
