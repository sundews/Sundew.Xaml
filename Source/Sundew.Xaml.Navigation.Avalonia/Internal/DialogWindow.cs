// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogWindow.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using Avalonia.Controls;
using Sundew.Navigation;

/// <summary>
/// The window of a dialog.
/// </summary>
internal sealed class DialogWindow : IDisposable
{
    private readonly NavigationDialog dialog;
    private readonly Window window;
    private readonly Window owner;
    private bool isClosed;

    public DialogWindow(NavigationDialog dialog, Window window, Window owner)
    {
        this.dialog = dialog;
        this.window = window;
        this.owner = owner;
        window.Content = new NavigationHost { Navigator = dialog.Navigator };
        window.Closing += this.OnClosing;
        window.Closed += this.OnClosed;
        window.KeyDown += (_, e) => DialogInput.CloseOnEscape(dialog, e);
        if (owner.IsVisible)
        {
            this.Show();
        }
        else
        {
            owner.Opened += this.OnOwnerOpened;
        }
    }

    public void Dispose()
    {
        this.owner.Opened -= this.OnOwnerOpened;
        if (!this.isClosed)
        {
            this.isClosed = true;
            this.window.Close();
        }
    }

    private void OnOwnerOpened(object? sender, EventArgs e)
    {
        this.owner.Opened -= this.OnOwnerOpened;
        this.Show();
    }

    private void Show()
    {
        // The task ends with the window; what the dialog gives comes through its navigator.
        _ = this.window.ShowDialog(this.owner);
    }

    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        // A dialog that goes down with the app stays open in the session, so it is there again after a restart.
        if (!this.isClosed && e.CloseReason is WindowCloseReason.WindowClosing or WindowCloseReason.Undefined)
        {
            e.Cancel = true;
            await this.dialog.CloseAsync();
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        this.isClosed = true;
    }
}
