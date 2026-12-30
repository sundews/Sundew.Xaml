// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WindowDialogPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using Sundew.Navigation;
#if SUNDEW_WINUI
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Sundew.Xaml.Navigation.Internal;
#endif

/// <summary>
/// Shows each dialog in a modal window of its own. Uno has no modal windows, so there it is shown in an overlay instead.
/// </summary>
public class WindowDialogPresenter : DialogPresenter
{
    private readonly DialogPresenter fallback;

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowDialogPresenter"/> class.
    /// </summary>
    /// <param name="fallback">Shows the dialogs where there are no modal windows. The default is an <see cref="OverlayDialogPresenter"/>.</param>
    public WindowDialogPresenter(DialogPresenter? fallback = null)
    {
        this.fallback = fallback ?? new OverlayDialogPresenter();
    }

    /// <inheritdoc/>
    public override IDisposable Open(NavigationDialog dialog, NavigationHost owner)
    {
#if SUNDEW_WINUI
        if (owner.XamlRoot?.ContentIslandEnvironment is { } environment && AppWindow.GetFromWindowId(environment.AppWindowId) is { } ownerWindow)
        {
            return new DialogWindow(dialog, this.CreateWindow(dialog, ownerWindow), ownerWindow, owner);
        }
#endif
        return this.fallback.Open(dialog, owner);
    }

#if SUNDEW_WINUI
    /// <summary>
    /// Creates the window, whose content is set afterwards. By default it has the title of the owner and only a close button. It always takes the size of its content.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="owner">The window that owns it.</param>
    /// <returns>The window.</returns>
    protected virtual Window CreateWindow(NavigationDialog dialog, AppWindow owner)
    {
        var window = new Window { Title = owner.Title };
        window.AppWindow.SetPresenter(OverlappedPresenter.CreateForDialog());
        return window;
    }
#endif
}
