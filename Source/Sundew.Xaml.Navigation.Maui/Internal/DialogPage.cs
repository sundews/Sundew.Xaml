// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogPage.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.Linq;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Sundew.Navigation;

/// <summary>
/// The modal page of a window that holds its dialogs, the topmost last. It is open while there are any.
/// One page for all of them, because MAUI can only take away the topmost modal page, and dialogs can close in any order.
/// </summary>
internal sealed class DialogPage : ContentPage
{
    private static readonly BindableProperty DialogPageProperty = BindableProperty.CreateAttached("DialogPage", typeof(DialogPage), typeof(DialogPage), null);

    private readonly Window window;
    private readonly Grid layers = new() { SafeAreaEdges = SafeAreaEdges.None };
    private bool isUpdating;
    private bool isWindowGone;

    private DialogPage(Window window)
    {
        this.window = window;

        // With a background of its own, the page below stays where it is and is seen through this one.
        this.BackgroundColor = Colors.Transparent;
        this.SafeAreaEdges = SafeAreaEdges.None;
        this.Content = this.layers;
        window.ModalPopped += (_, e) =>
        {
            if (e.Modal != this)
            {
                // A modal page of the app was in the way.
                this.Update();
            }
        };
        window.Destroying += (_, _) => this.isWindowGone = true;
        window.Created += (_, _) =>
        {
            this.isWindowGone = false;
            this.Update();
        };
#if WINDOWS
        _ = new DialogKeyboard(this);
#endif
    }

    private DialogLayer? Topmost => this.layers.Children.LastOrDefault() as DialogLayer;

    public static DialogPage For(Window window)
    {
        if (window.GetValue(DialogPageProperty) is not DialogPage page)
        {
            page = new DialogPage(window);
            window.SetValue(DialogPageProperty, page);
        }

        return page;
    }

    public IDisposable Open(NavigationDialog dialog, Border container, DataTemplateSelector? viewTemplateSelector)
    {
        var layer = new DialogLayer(dialog, container, viewTemplateSelector);
        this.layers.Children.Add(layer);
        this.Update();
        return new Layer(this, layer);
    }

    /// <summary>
    /// Closes the topmost dialog, whatever it could go back to.
    /// </summary>
    public async void CloseTopmost()
    {
        if (this.Topmost is { } layer)
        {
            await layer.Dialog.CloseAsync();
        }
    }

    /// <inheritdoc/>
    protected override bool OnBackButtonPressed()
    {
        // MAUI would take the whole page away, and nobody would be asked.
        if (this.Topmost is { } layer)
        {
            BackRequest.Start(layer.Dialog.Navigator.Session);
        }

        return true;
    }

    private void Close(DialogLayer layer)
    {
        if (this.layers.Children.Remove(layer))
        {
            layer.DisconnectHandlers();

            // Whoever gets the result can open the next dialog, which then finds the page still there.
            UIThread.Post(this.Update);
        }
    }

    private async void Update()
    {
        if (this.isUpdating)
        {
            return;
        }

        this.isUpdating = true;
        try
        {
            // Nothing can be taken off a window that is gone.
            while (!this.isWindowGone)
            {
                var modalStack = this.window.Navigation.ModalStack;
                var isOpen = modalStack.Contains(this);
                if (isOpen == this.layers.Children.Count > 0 || (isOpen && modalStack[^1] != this))
                {
                    return;
                }

                if (!isOpen)
                {
                    await this.window.Navigation.PushModalAsync(this, false);
                }
                else if (await this.window.Navigation.PopModalAsync(false) == null)
                {
                    // The app has cancelled it.
                    return;
                }
            }
        }
        finally
        {
            this.isUpdating = false;
        }
    }

    private sealed class Layer(DialogPage page, DialogLayer layer) : IDisposable
    {
        public void Dispose()
        {
            page.Close(layer);
        }
    }
}
