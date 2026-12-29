// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogConnection.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using Avalonia.Threading;
using Sundew.Navigation;

/// <summary>
/// Opens the container of a dialog when the page it belongs to comes on the screen, and takes it away when that goes.
/// </summary>
internal sealed class DialogConnection : IDisposable
{
    private readonly DialogPresenter presenter;
    private readonly NavigationDialog dialog;
    private NavigationHost? owner;
    private IDisposable? container;
    private bool isDisposed;

    public DialogConnection(DialogPresenter presenter, NavigationDialog dialog)
    {
        this.presenter = presenter;
        this.dialog = dialog;
        dialog.OwnerPage.HostChanged += this.OnHostChanged;
    }

    public void Update()
    {
        if (this.isDisposed)
        {
            return;
        }

        var newOwner = this.dialog.OwnerPage.Host as NavigationHost;
        if (this.owner == newOwner)
        {
            return;
        }

        this.Close();
        if (newOwner != null)
        {
            this.container = this.presenter.Open(this.dialog, newOwner);
            this.owner = newOwner;
        }
    }

    public void Dispose()
    {
        this.isDisposed = true;
        this.dialog.OwnerPage.HostChanged -= this.OnHostChanged;
        this.Close();
    }

    private void OnHostChanged(object? sender, EventArgs e)
    {
        // The host is just being added to or removed from the visual tree, which is no time to change it.
        Dispatcher.UIThread.Post(this.Update);
    }

    private void Close()
    {
        this.owner = null;
        var closing = this.container;
        this.container = null;
        closing?.Dispose();
    }
}
