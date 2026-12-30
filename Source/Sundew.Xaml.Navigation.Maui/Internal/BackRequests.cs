// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BackRequests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

#if WINDOWS
namespace Sundew.Xaml.Navigation.Internal;

using System;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;

/// <summary>
/// Turns Alt+Left and the back keys and buttons of keyboards and mice into going back, while the outermost host is on the screen. MAUI only knows the back button in its title bar.
/// </summary>
internal sealed class BackRequests
{
    private readonly NavigationHostPage host;
    private readonly PointerEventHandler pointerPressed;
    private readonly KeyboardAccelerator[] accelerators;
    private UIElement? root;

    public BackRequests(NavigationHostPage host)
    {
        this.host = host;
        this.pointerPressed = this.OnPointerPressed;
        this.accelerators =
        [
            new KeyboardAccelerator { Key = VirtualKey.Left, Modifiers = VirtualKeyModifiers.Menu },
            new KeyboardAccelerator { Key = VirtualKey.GoBack },
        ];
        foreach (var accelerator in this.accelerators)
        {
            accelerator.Invoked += (_, e) => e.Handled = this.host.GoBack();
        }

        host.Loaded += this.OnLoaded;
        host.Unloaded += this.OnUnloaded;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        this.Detach();
        if (this.host.Parent is not Microsoft.Maui.Controls.Window { Handler.PlatformView: Window { Content: { } content } })
        {
            // The host around it goes back for this one too.
            return;
        }

        // Dialogs are beside the page and not inside it, and a ScrollViewer handles any button that is pressed on it.
        this.root = content;
        content.AddHandler(UIElement.PointerPressedEvent, this.pointerPressed, true);

        // Otherwise the keys are shown in a tooltip over everything.
        content.KeyboardAcceleratorPlacementMode = KeyboardAcceleratorPlacementMode.Hidden;
        foreach (var accelerator in this.accelerators)
        {
            content.KeyboardAccelerators.Add(accelerator);
        }
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        this.Detach();
    }

    private void Detach()
    {
        if (this.root is not { } content)
        {
            return;
        }

        this.root = null;
        content.RemoveHandler(UIElement.PointerPressedEvent, this.pointerPressed);
        foreach (var accelerator in this.accelerators)
        {
            content.KeyboardAccelerators.Remove(accelerator);
        }
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (e.GetCurrentPoint(null).Properties.PointerUpdateKind == PointerUpdateKind.XButton1Pressed)
        {
            e.Handled = this.host.GoBack();
        }
    }
}
#endif
