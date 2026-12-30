// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogKeyboard.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

#if WINDOWS
namespace Sundew.Xaml.Navigation.Internal;

using System;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;
using Windows.UI.Core;

/// <summary>
/// Keeps the keyboard in the dialogs while they are open, and closes the topmost with Escape. The page below is still there on Windows, and Tab would go to it.
/// </summary>
internal sealed class DialogKeyboard
{
    private readonly DialogPage page;
    private Control? root;
    private Control? previousFocus;

    public DialogKeyboard(DialogPage page)
    {
        this.page = page;
        page.Loaded += this.OnLoaded;
        page.Unloaded += this.OnUnloaded;
    }

    private static Control? FindRoot(DependencyObject? element)
    {
        // What MAUI puts around a modal page is the outermost control inside the panel with all of them.
        Control? found = null;
        for (var parent = element; parent != null; parent = VisualTreeHelper.GetParent(parent))
        {
            found = parent as Control ?? found;
        }

        return found;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        if (this.root != null || FindRoot(this.page.Handler?.PlatformView as DependencyObject) is not { } newRoot)
        {
            return;
        }

        this.root = newRoot;
        this.previousFocus = FocusManager.GetFocusedElement(newRoot.XamlRoot) as Control;
        newRoot.TabFocusNavigation = KeyboardNavigationMode.Cycle;
        newRoot.KeyDown += this.OnKeyDown;

        // Tab goes to the first control of the dialog from here, but nothing in it is chosen yet.
        newRoot.IsTabStop = true;
        newRoot.UseSystemFocusVisuals = false;
        newRoot.Focus(FocusState.Programmatic);
        newRoot.LostFocus += OnLostFocus;

        static void OnLostFocus(object sender, RoutedEventArgs e)
        {
            var control = (Control)sender;
            control.IsTabStop = false;
            control.LostFocus -= OnLostFocus;
        }
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        this.root?.KeyDown -= this.OnKeyDown;
        this.root = null;
        if (this.previousFocus is { IsLoaded: true } control)
        {
            control.Focus(FocusState.Programmatic);
        }

        this.previousFocus = null;
    }

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e is { Handled: false, Key: VirtualKey.Escape } && !IsPressed(VirtualKey.Control) && !IsPressed(VirtualKey.Shift) && !IsPressed(VirtualKey.Menu))
        {
            e.Handled = true;
            this.page.CloseTopmost();
        }

        static bool IsPressed(VirtualKey key) => InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
    }
}
#endif
