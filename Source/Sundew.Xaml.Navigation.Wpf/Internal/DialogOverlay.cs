// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogOverlay.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Sundew.Navigation;

/// <summary>
/// Covers everything else, so only the dialog can be used, and keeps the keyboard inside it.
/// </summary>
internal sealed class DialogOverlay : Adorner, IDisposable
{
    private readonly AdornerLayer layer;
    private readonly AdornerDecorator content;
    private readonly IReadOnlyList<UIElement> covered;
    private readonly IInputElement? previousFocus;

    public DialogOverlay(NavigationDialog dialog, Decorator container, NavigationHost owner, AdornerDecorator decorator)
        : base(decorator.Child)
    {
        this.layer = decorator.AdornerLayer;
        var host = new NavigationHost { Navigator = dialog.Navigator, OwnerHost = owner };
        container.Child = host;
        var background = new SolidColorBrush(Colors.Black) { Opacity = 0.4 };
        background.Freeze();
        var cover = new Grid { Background = background, Children = { container } };
        KeyboardNavigation.SetTabNavigation(cover, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetControlTabNavigation(cover, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(cover, KeyboardNavigationMode.Contained);

        // A layer of its own, or what the pages show in one, as the frame around a wrong value, would stay when they are gone.
        this.content = new AdornerDecorator { Child = cover };
        this.AddLogicalChild(this.content);
        this.AddVisualChild(this.content);
        DialogInput.Attach(dialog, this, true);
        AccessKeyManager.AddAccessKeyPressedHandler(this, this.OnAccessKeyPressed);

        var root = PresentationSource.FromVisual(decorator)?.RootVisual as UIElement;
        var hasKeyboard = root?.IsKeyboardFocusWithin == true;
        this.previousFocus = hasKeyboard ? Keyboard.FocusedElement : FocusManager.GetFocusedElement(FocusManager.GetFocusScope(decorator));

        this.covered = (this.layer.GetAdorners(this.AdornedElement) ?? []).OfType<DialogOverlay>().Prepend(this.AdornedElement).ToArray();
        this.layer.Add(this);
        ElementTree.Focus(host.FocusTarget, hasKeyboard);
        foreach (var element in this.covered)
        {
            element.PreviewGotKeyboardFocus += this.OnCoveredPreviewGotKeyboardFocus;
        }
    }

    protected override int VisualChildrenCount => 1;

    // Without it, the dialog gets no colors, fonts or resources from the window.
    protected override IEnumerator LogicalChildren => new[] { this.content }.GetEnumerator();

    public void Dispose()
    {
        foreach (var element in this.covered)
        {
            element.PreviewGotKeyboardFocus -= this.OnCoveredPreviewGotKeyboardFocus;
        }

        var hadFocus = ElementTree.HasFocus(this);
        var hadKeyboard = this.IsKeyboardFocusWithin;
        if (hadFocus && this.previousFocus is DependencyObject previous && PresentationSource.FromDependencyObject(previous) == PresentationSource.FromVisual(this))
        {
            ElementTree.Focus(this.previousFocus, hadKeyboard);
        }

        this.layer.Remove(this);
    }

    protected override Visual GetVisualChild(int index) => this.content;

    protected override Size ArrangeOverride(Size finalSize)
    {
        this.content.Arrange(new Rect(finalSize));
        return finalSize;
    }

    private void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        // Otherwise Enter and Escape also go to the default and the cancel button of the page below.
        if (e.Scope == null)
        {
            e.Scope = this;
            e.Handled = true;
        }
    }

    private void OnCoveredPreviewGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        e.Handled = true;
    }
}
