// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogLayer.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Sundew.Navigation;

/// <summary>
/// A dialog above everything that is dimmed by this.
/// </summary>
internal sealed class DialogLayer : Grid
{
    public DialogLayer(NavigationDialog dialog, Border container, DataTemplateSelector? viewTemplateSelector)
    {
        this.Dialog = dialog;
        this.BackgroundColor = Colors.Black.WithAlpha(0.4f);

        // The background goes to the edges of the screen, the dialog keeps clear of the system bars and the keyboard.
        this.SafeAreaEdges = SafeAreaEdges.All;
        container.Content = new NavigationHost { Navigator = dialog.Navigator, ViewTemplateSelector = viewTemplateSelector };
        this.Children.Add(container);
    }

    public NavigationDialog Dialog { get; }
}
