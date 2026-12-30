// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OverlayDialogPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Sundew.Navigation;
using Sundew.Xaml.Navigation.Internal;

/// <summary>
/// Shows each dialog in an overlay above everything else in the window or on the screen.
/// </summary>
public class OverlayDialogPresenter : DialogPresenter
{
    /// <inheritdoc/>
    public override IDisposable Open(NavigationDialog dialog, NavigationHost owner)
    {
        return new DialogOverlay(dialog, this.CreateContainer(dialog, owner), owner);
    }

    /// <summary>
    /// Creates the control around the pages of the dialog, whose content is set afterwards. By default it is centered and looks like a flyout.
    /// The space the system bars and the keyboard take is kept free outside it.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="owner">The host that shows the page the dialog belongs to.</param>
    /// <returns>The container.</returns>
    protected virtual ContentControl CreateContainer(NavigationDialog dialog, NavigationHost owner)
    {
        var container = new FlyoutPresenter
        {
            Margin = new Thickness(24),
            Padding = new Thickness(0),
            MaxWidth = double.PositiveInfinity,
            MaxHeight = double.PositiveInfinity,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        // A page scrolls by itself where it needs to, and cannot do that inside something that scrolls.
        ScrollViewer.SetHorizontalScrollMode(container, ScrollMode.Disabled);
        ScrollViewer.SetHorizontalScrollBarVisibility(container, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollMode(container, ScrollMode.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(container, ScrollBarVisibility.Disabled);
        return container;
    }
}
