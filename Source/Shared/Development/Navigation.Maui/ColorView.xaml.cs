// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ColorView.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Development.Navigation;

using System;
using Microsoft.Maui.Controls;

/// <summary>
/// A view that is a page itself, which only the host of the outermost navigator can show.
/// </summary>
public partial class ColorView : ContentPage
{
    public ColorView()
    {
        this.InitializeComponent();
    }

    private void OnColorClicked(object? sender, EventArgs e)
    {
        ((ColorViewModel)this.BindingContext).PickCommand.Execute(((Button)sender!).BindingContext);
    }
}
