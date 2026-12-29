// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OverlayDialogPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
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
        var layer = OverlayLayer.GetOverlayLayer(owner)
                    ?? throw new InvalidOperationException($"There is no {nameof(OverlayLayer)} above {owner.GetType()} to show a dialog in.");
        return new DialogOverlay(dialog, this.CreateContainer(dialog, owner), layer);
    }

    /// <summary>
    /// Creates the control around the pages of the dialog, whose child is set afterwards. By default it is centered and has the background of the window.
    /// The space the system bars and the keyboard take is kept free outside it.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="owner">The host that shows the page the dialog belongs to.</param>
    /// <returns>The container.</returns>
    protected virtual Decorator CreateContainer(NavigationDialog dialog, NavigationHost owner)
    {
        var container = new Border
        {
            Margin = new Thickness(24),
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (TopLevel.GetTopLevel(owner) is { } topLevel)
        {
            container.Bind(Border.BackgroundProperty, topLevel.GetObservable(TemplatedControl.BackgroundProperty));
        }

        return container;
    }
}
