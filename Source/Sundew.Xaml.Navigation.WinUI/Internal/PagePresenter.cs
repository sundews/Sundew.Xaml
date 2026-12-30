// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PagePresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

/// <summary>
/// Holds a view while it is shown. Transitions move and fade this, so what an app sets on its view stays as it is.
/// </summary>
internal sealed partial class PagePresenter : UserControl
{
    public PagePresenter()
    {
        this.IsTabStop = false;
        this.UseSystemFocusVisuals = false;
        this.LostFocus += this.OnLostFocus;
    }

    /// <summary>
    /// Takes the keyboard until something on the page has it. It cannot be reached with Tab.
    /// </summary>
    public void TakeFocus()
    {
        this.IsTabStop = true;
        if (!this.Focus(FocusState.Programmatic))
        {
            this.IsTabStop = false;
        }
    }

    private void OnLostFocus(object sender, RoutedEventArgs e)
    {
        this.IsTabStop = false;
    }
}
