// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Sundew.Navigation;
using Sundew.Xaml.Navigation.Internal;

/// <summary>
/// Shows a dialog as long as it is open and the page that opened it is on the screen.
/// A dialog of a restored session can be open before its page has a view, and on Android the screen can be replaced while the app runs. Both are taken care of here.
/// </summary>
public abstract class DialogPresenter : IDialogPresenter
{
    private readonly Dictionary<NavigationDialog, DialogConnection> connections = new();

    /// <inheritdoc/>
    public ValueTask ShowAsync(NavigationDialog dialog)
    {
        var connection = new DialogConnection(this, dialog);
        this.connections.Add(dialog, connection);
        try
        {
            connection.Update();
        }
        catch
        {
            this.connections.Remove(dialog);
            connection.Dispose();
            throw;
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask CloseAsync(NavigationDialog dialog)
    {
        if (this.connections.Remove(dialog, out var connection))
        {
            connection.Dispose();
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Opens a container with a <see cref="NavigationHost"/> for the navigator of the dialog.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="owner">The host that shows the page the dialog belongs to.</param>
    /// <returns>Takes the container away when it is disposed.</returns>
    public abstract IDisposable Open(NavigationDialog dialog, NavigationHost owner);
}
