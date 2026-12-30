// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OverlayDialogPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Sundew.Navigation;
using Sundew.Xaml.Navigation.Internal;

/// <summary>
/// Shows each dialog above everything else in the window. The window gets a modal page for it that one can see through.
/// </summary>
public class OverlayDialogPresenter : DialogPresenter
{
    /// <inheritdoc/>
    public override IDisposable Open(NavigationDialog dialog, VisualElement owner)
    {
        var window = owner.Window ?? throw new InvalidOperationException($"{owner.GetType()} is not in a window, so it cannot show a dialog.");
        return DialogPage.For(window).Open(dialog, this.CreateContainer(dialog, owner), PageViews.FindTemplateSelector(owner));
    }

    /// <summary>
    /// Creates the border around the pages of the dialog, whose content is set afterwards. By default it is centered, and white or nearly black as the theme of the app asks for.
    /// The space the system bars and the keyboard take is kept free outside it.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="owner">The host that shows the page the dialog belongs to.</param>
    /// <returns>The container.</returns>
    protected virtual Border CreateContainer(NavigationDialog dialog, VisualElement owner)
    {
        var container = new Border
        {
            Margin = new Thickness(24),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
        };
        container.SetAppThemeColor(VisualElement.BackgroundColorProperty, Colors.White, Color.FromRgb(0x20, 0x20, 0x20));
        return container;
    }
}
