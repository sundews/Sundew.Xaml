// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogOverlay.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Sundew.Navigation;

/// <summary>
/// Covers everything else, so only the dialog can be used, and keeps the keyboard inside it.
/// </summary>
internal sealed partial class DialogOverlay : IDisposable
{
    private readonly NavigationDialog dialog;
    private readonly ContentControl container;
    private readonly NavigationHost host;
    private readonly Grid layer;
    private readonly XamlRoot xamlRoot;
    private readonly Popup popup;
    private readonly Thickness margin;
    private readonly ScreenInsets insets;
    private readonly Control? previousFocus;

    public DialogOverlay(NavigationDialog dialog, ContentControl container, NavigationHost owner)
    {
        this.dialog = dialog;
        this.container = container;
        this.xamlRoot = owner.XamlRoot ?? throw new InvalidOperationException($"{owner.GetType()} is not on the screen, so it cannot show a dialog.");
        this.margin = container.Margin;
        this.previousFocus = FocusManager.GetFocusedElement(this.xamlRoot) as Control;
        this.host = new NavigationHost { Navigator = dialog.Navigator, ViewTemplateSelector = owner.FindViewTemplateSelector() };
        this.host.Loaded += this.OnHostLoaded;
        container.Content = this.host;
        this.layer = new Grid
        {
            Background = new SolidColorBrush(Colors.Black) { Opacity = 0.4 },
            RequestedTheme = owner.ActualTheme,
            TabFocusNavigation = KeyboardNavigationMode.Cycle,
            Children = { container },
        };
        this.layer.KeyDown += this.OnKeyDown;

        this.insets = new ScreenInsets(this.UpdateMargin);
        this.popup = new Popup { XamlRoot = this.xamlRoot, Child = this.layer };
        this.xamlRoot.Changed += this.OnXamlRootChanged;
        this.UpdateSize();
        this.UpdateMargin();
        this.popup.IsOpen = true;
    }

    public void Dispose()
    {
        this.xamlRoot.Changed -= this.OnXamlRootChanged;
        this.insets.Dispose();
        var hadFocus = VisualTree.HasFocus(this.layer);
        this.popup.IsOpen = false;
        this.popup.Child = null;
        if (hadFocus && this.previousFocus is { IsLoaded: true })
        {
            this.previousFocus.Focus(FocusState.Programmatic);
        }
    }

    private void OnHostLoaded(object sender, RoutedEventArgs e)
    {
        // It listens to this itself, so it has its page by now.
        this.host.FocusPage();
    }

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        DialogInput.CloseOnEscape(this.dialog, e);
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        this.UpdateSize();
    }

    private void UpdateSize()
    {
        this.layer.Width = this.xamlRoot.Size.Width;
        this.layer.Height = this.xamlRoot.Size.Height;
    }

    private void UpdateMargin()
    {
        var taken = this.insets.Value;
        this.container.Margin = new Thickness(this.margin.Left + taken.Left, this.margin.Top + taken.Top, this.margin.Right + taken.Right, this.margin.Bottom + taken.Bottom);
    }
}
