// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ColorView.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Development.Navigation;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

public sealed partial class ColorView : UserControl
{
    public ColorView()
    {
        this.InitializeComponent();
    }

    public ColorViewModel ViewModel => (ColorViewModel)this.DataContext;

    private void OnColorClick(object sender, RoutedEventArgs e)
    {
        this.ViewModel.PickCommand.Execute(((FrameworkElement)sender).DataContext);
    }
}
