// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WorkspaceView.xaml.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Development.Navigation;

using Microsoft.UI.Xaml.Controls;

public sealed partial class WorkspaceView : UserControl
{
    public WorkspaceView()
    {
        this.InitializeComponent();
    }

    public WorkspaceViewModel ViewModel => (WorkspaceViewModel)this.DataContext;
}
