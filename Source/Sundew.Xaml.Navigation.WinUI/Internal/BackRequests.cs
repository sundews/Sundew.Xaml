// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BackRequests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.ComponentModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Sundew.Navigation;
using Windows.System;
#if !SUNDEW_WINUI
using Microsoft.UI.Xaml.Controls;
using Windows.UI.Core;
#endif

/// <summary>
/// Turns Alt+Left, the back keys and buttons of keyboards and mice, and the back of a phone or a browser into going back, as long as there is something to go back to.
/// </summary>
internal sealed partial class BackRequests : IDisposable
{
    private readonly NavigationSession session;
    private readonly NavigationHost host;
    private readonly UIElement root;
    private readonly PointerEventHandler pointerPressed;
    private readonly KeyboardAccelerator[] accelerators;
    private bool isListening;

    public BackRequests(NavigationHost host, NavigationSession session)
    {
        this.host = host;
        this.session = session;
        this.root = VisualTree.GetAncestors(host).LastOrDefault() ?? host;
        this.pointerPressed = this.OnPointerPressed;
        this.root.AddHandler(UIElement.PointerPressedEvent, this.pointerPressed, false);

        // A ScrollViewer handles any button that is pressed on a page.
        host.AddHandler(UIElement.PointerPressedEvent, this.pointerPressed, true);
#if !SUNDEW_WINUI
        this.root.PreviewKeyDown += this.OnPreviewKeyDown;
#endif

        // They work anywhere in the window, wherever the keyboard is.
        this.accelerators =
        [
            new KeyboardAccelerator { Key = VirtualKey.Left, Modifiers = VirtualKeyModifiers.Menu },
            new KeyboardAccelerator { Key = VirtualKey.GoBack },
        ];
        foreach (var accelerator in this.accelerators)
        {
            accelerator.Invoked += this.OnAcceleratorInvoked;
            host.KeyboardAccelerators.Add(accelerator);
        }

        session.PropertyChanged += this.OnSessionPropertyChanged;
        this.UpdatePlatform();
    }

    public void Dispose()
    {
        this.session.PropertyChanged -= this.OnSessionPropertyChanged;
        this.root.RemoveHandler(UIElement.PointerPressedEvent, this.pointerPressed);
        this.host.RemoveHandler(UIElement.PointerPressedEvent, this.pointerPressed);
#if !SUNDEW_WINUI
        this.root.PreviewKeyDown -= this.OnPreviewKeyDown;
#endif
        foreach (var accelerator in this.accelerators)
        {
            accelerator.Invoked -= this.OnAcceleratorInvoked;
            this.host.KeyboardAccelerators.Remove(accelerator);
        }

        this.Listen(false);
    }

    private void OnSessionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        this.UpdatePlatform();
    }

    private void UpdatePlatform()
    {
        // Android 16 takes an app that listens at its word, and does not leave it even if the request is not handled.
        this.Listen(this.session.CanGoBack);
    }

    private void Listen(bool listen)
    {
        if (this.isListening == listen)
        {
            return;
        }

        this.isListening = listen;
#if !SUNDEW_WINUI
        if (listen)
        {
            SystemNavigationManager.GetForCurrentView().BackRequested += this.OnBackRequested;
        }
        else
        {
            SystemNavigationManager.GetForCurrentView().BackRequested -= this.OnBackRequested;
        }
#endif
    }

#if !SUNDEW_WINUI
    private void OnPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        // While nothing has the keyboard, Uno lets the arrow move the focus before it asks for accelerators.
        if (e.Key == VirtualKey.Left && VisualTree.IsPressed(VirtualKey.Menu) && FocusManager.GetFocusedElement(this.host.XamlRoot!) is not Control)
        {
            e.Handled = this.GoBack();
        }
    }

    private void OnBackRequested(object? sender, BackRequestedEventArgs e)
    {
        if (!e.Handled)
        {
            e.Handled = this.GoBack();
        }
    }
#endif

    private void OnAcceleratorInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs e)
    {
        e.Handled = this.GoBack();
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (e.GetCurrentPoint(null).Properties.PointerUpdateKind == Microsoft.UI.Input.PointerUpdateKind.XButton1Pressed)
        {
            e.Handled = this.GoBack();
        }
    }

    private bool GoBack()
    {
        if (!this.session.CanGoBack)
        {
            return false;
        }

        Start(this.session);
        return true;

        static async void Start(NavigationSession session) => await session.GoBackAsync();
    }
}
