// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConfirmView.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Development.Navigation;

using Microsoft.UI.Xaml.Controls;

public sealed partial class ConfirmView : UserControl
{
    public ConfirmView()
    {
        this.InitializeComponent();
    }

    public ConfirmViewModel ViewModel => (ConfirmViewModel)this.DataContext;
}
