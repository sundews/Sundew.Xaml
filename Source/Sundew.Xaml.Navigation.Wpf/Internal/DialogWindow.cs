// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogWindow.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.ComponentModel;
using System.Windows;
using Sundew.Navigation;

/// <summary>
/// The window of a dialog.
/// </summary>
internal sealed class DialogWindow : IDisposable
{
    private readonly NavigationDialog dialog;
    private readonly Window window;
    private readonly Window owner;
    private bool isBlocking;
    private bool isClosed;

    public DialogWindow(NavigationDialog dialog, Window window, Window owner, NavigationHost ownerHost)
    {
        this.dialog = dialog;
        this.window = window;
        this.owner = owner;
        window.Content = new NavigationHost { Navigator = dialog.Navigator, OwnerHost = ownerHost };
        window.Closing += this.OnClosing;
        window.Closed += this.OnClosed;
        DialogInput.Attach(dialog, window, false);
        if (owner.IsVisible)
        {
            this.Show();
        }
        else
        {
            owner.IsVisibleChanged += this.OnOwnerIsVisibleChanged;
        }
    }

    public void Dispose()
    {
        this.owner.IsVisibleChanged -= this.OnOwnerIsVisibleChanged;
        if (!this.isClosed)
        {
            this.isClosed = true;

            // Before the window goes, or Windows activates another app.
            this.Unblock();
            if (this.window.IsActive)
            {
                ModalOwner.Activate(this.owner);
            }

            this.window.Close();
        }
    }

    private void OnOwnerIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (this.owner.IsVisible)
        {
            this.owner.IsVisibleChanged -= this.OnOwnerIsVisibleChanged;
            this.Show();
        }
    }

    private void Show()
    {
        this.window.Owner = this.owner;
        this.isBlocking = true;
        ModalOwner.Block(this.owner);
        this.window.Show();
    }

    private void Unblock()
    {
        if (this.isBlocking)
        {
            this.isBlocking = false;
            ModalOwner.Unblock(this.owner);
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        // A dialog that goes down with the window of its page stays open in the session, so it is there again after a restart.
        if (!this.isClosed && !e.Cancel && this.dialog.OwnerPage.Host != null)
        {
            e.Cancel = true;

            // A window cannot be closed while it is asked whether it may.
            UIThread.Post(this.CloseDialog);
        }
    }

    private async void CloseDialog()
    {
        await this.dialog.CloseAsync();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        this.isClosed = true;
        this.Unblock();
    }
}
