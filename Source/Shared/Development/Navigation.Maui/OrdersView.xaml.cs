// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OrdersView.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Development.Navigation;

using System;
using Microsoft.Maui.Controls;

public partial class OrdersView : ContentView
{
    public OrdersView()
    {
        this.InitializeComponent();
    }

    private void OnOrderClicked(object? sender, EventArgs e)
    {
        ((OrdersViewModel)this.BindingContext).OpenCommand.Execute(((Button)sender!).BindingContext);
    }
}
