// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConfirmDetailsView.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Development.Navigation;

using Microsoft.UI.Xaml.Controls;

public sealed partial class ConfirmDetailsView : UserControl
{
    public ConfirmDetailsView()
    {
        this.InitializeComponent();
    }

    // The tests also show other view models with this.
    public ConfirmDetailsViewModel? ViewModel => this.DataContext as ConfirmDetailsViewModel;
}
