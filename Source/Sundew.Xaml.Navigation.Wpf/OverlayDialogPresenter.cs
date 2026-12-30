// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OverlayDialogPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using Sundew.Navigation;
using Sundew.Xaml.Navigation.Internal;

/// <summary>
/// Shows each dialog in an overlay above everything else in the window. What has a window handle of its own, such as a browser, is always above that.
/// </summary>
public class OverlayDialogPresenter : DialogPresenter
{
    private const string FluentBackgroundKey = "ApplicationBackgroundBrush";

    /// <inheritdoc/>
    public override IDisposable Open(NavigationDialog dialog, NavigationHost owner)
    {
        // The outermost, since the nearest can be that of something that scrolls.
        var decorator = ElementTree.GetAncestors(owner).OfType<AdornerDecorator>().LastOrDefault(x => x.Child != null)
                        ?? throw new InvalidOperationException($"There is no {nameof(AdornerDecorator)} above {owner.GetType()} to show a dialog in. The template of a window has one by default.");
        return new DialogOverlay(dialog, this.CreateContainer(dialog, owner), owner, decorator);
    }

    /// <summary>
    /// Creates the control around the pages of the dialog, whose child is set afterwards. By default it is centered and has the background of the window.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="owner">The host that shows the page the dialog belongs to.</param>
    /// <returns>The container.</returns>
    protected virtual Decorator CreateContainer(NavigationDialog dialog, NavigationHost owner)
    {
        var container = new Border
        {
            Margin = new Thickness(24),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (Window.GetWindow(owner) is { Background: SolidColorBrush { Color.A: 255, Opacity: 1 } } window)
        {
            container.SetBinding(Border.BackgroundProperty, new Binding { Source = window, Path = new PropertyPath(Control.BackgroundProperty) });
        }
        else
        {
            // One that can be seen through is for what is behind the window, not for the page below.
            // So it is in the Fluent theme, which has the color of the window under a name of its own. The colors of the system do not follow the theme.
            container.SetResourceReference(Border.BackgroundProperty, owner.TryFindResource(FluentBackgroundKey) is Brush ? FluentBackgroundKey : SystemColors.WindowBrushKey);
        }

        return container;
    }
}
