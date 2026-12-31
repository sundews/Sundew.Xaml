// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OverlayDialogPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Shows each dialog in a modal <c>dialog</c> element, as long as it is open and the page that opened it is on the screen. Style it with the class <c>sundew-navigation-dialog</c>.
/// </summary>
public sealed class OverlayDialogPresenter : IDialogPresenter
{
    private readonly Dictionary<NavigationDialog, EventHandler> shownDialogs = new();

    /// <inheritdoc/>
    public ValueTask ShowAsync(NavigationDialog dialog)
    {
        // A dialog of a restored session is open before its page has a host, and the page can move to another one.
        var host = (NavigationHost?)null;
        void Update(object? sender, EventArgs e)
        {
            var newHost = dialog.IsClosed ? null : dialog.OwnerPage.Host as NavigationHost;
            if (host != newHost)
            {
                host?.RemoveDialog(dialog);
                host = newHost;
                host?.AddDialog(dialog);
            }
        }

        this.shownDialogs.Add(dialog, Update);
        dialog.OwnerPage.HostChanged += Update;
        Update(null, EventArgs.Empty);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask CloseAsync(NavigationDialog dialog)
    {
        if (this.shownDialogs.Remove(dialog, out var update))
        {
            dialog.OwnerPage.HostChanged -= update;
            update(null, EventArgs.Empty);
        }

        return ValueTask.CompletedTask;
    }
}
