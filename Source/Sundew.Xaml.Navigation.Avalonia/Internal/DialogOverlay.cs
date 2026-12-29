// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogOverlay.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Sundew.Navigation;

/// <summary>
/// Covers everything else, so only the dialog can be used, and keeps the keyboard inside it.
/// </summary>
internal sealed class DialogOverlay : Panel, IDisposable
{
    private readonly NavigationDialog dialog;
    private readonly Decorator container;
    private readonly OverlayLayer layer;
    private readonly NavigationHost host;
    private readonly Thickness margin;
    private readonly IInsetsManager? insetsManager;
    private readonly IInputPane? inputPane;
    private readonly IInputElement? previousFocus;

    public DialogOverlay(NavigationDialog dialog, Decorator container, OverlayLayer layer)
    {
        this.dialog = dialog;
        this.container = container;
        this.layer = layer;
        this.margin = container.Margin;
        this.Background = new ImmutableSolidColorBrush(Colors.Black, 0.4);
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
        this.host = new NavigationHost { Navigator = dialog.Navigator };
        container.Child = this.host;
        this.Children.Add(container);

        var topLevel = TopLevel.GetTopLevel(layer);
        this.previousFocus = topLevel?.FocusManager?.GetFocusedElement();
        this.insetsManager = topLevel?.InsetsManager;
        this.inputPane = topLevel?.InputPane;
        if (this.insetsManager != null)
        {
            this.insetsManager.SafeAreaChanged += this.OnSafeAreaChanged;
        }

        if (this.inputPane != null)
        {
            this.inputPane.StateChanged += this.OnInputPaneStateChanged;
        }

        this.UpdateMargin();
        layer.Children.Add(this);
        this.host.FocusPage();
    }

    public void Dispose()
    {
        if (this.insetsManager != null)
        {
            this.insetsManager.SafeAreaChanged -= this.OnSafeAreaChanged;
        }

        if (this.inputPane != null)
        {
            this.inputPane.StateChanged -= this.OnInputPaneStateChanged;
        }

        var hadFocus = this.IsKeyboardFocusWithin;
        this.layer.Children.Remove(this);
        if (hadFocus)
        {
            this.previousFocus?.Focus();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        // The layer places its children but does not stretch them.
        var size = base.MeasureOverride(availableSize);
        return new Size(
            double.IsInfinity(availableSize.Width) ? size.Width : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? size.Height : availableSize.Height);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        DialogInput.CloseOnEscape(this.dialog, e);
    }

    private void OnSafeAreaChanged(object? sender, SafeAreaChangedArgs e)
    {
        this.UpdateMargin();
    }

    private void OnInputPaneStateChanged(object? sender, InputPaneStateEventArgs e)
    {
        this.UpdateMargin();
    }

    private void UpdateMargin()
    {
        var safeArea = this.insetsManager?.SafeAreaPadding ?? default;
        var keyboard = this.inputPane?.OccludedRect.Height ?? 0;
        this.container.Margin = this.margin + new Thickness(safeArea.Left, safeArea.Top, safeArea.Right, Math.Max(safeArea.Bottom, keyboard));
    }
}
