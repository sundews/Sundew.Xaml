// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WindowDialogPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using Avalonia.Controls;
using Sundew.Navigation;
using Sundew.Xaml.Navigation.Internal;

/// <summary>
/// Shows each dialog in a modal window of its own. Where the app has no windows, as on Android, on iOS and in a browser, it is shown in an overlay instead.
/// </summary>
public class WindowDialogPresenter : DialogPresenter
{
    private readonly DialogPresenter fallback;

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowDialogPresenter"/> class.
    /// </summary>
    /// <param name="fallback">Shows the dialogs of pages that are not in a window. The default is an <see cref="OverlayDialogPresenter"/>.</param>
    public WindowDialogPresenter(DialogPresenter? fallback = null)
    {
        this.fallback = fallback ?? new OverlayDialogPresenter();
    }

    /// <inheritdoc/>
    public override IDisposable Open(NavigationDialog dialog, NavigationHost owner)
    {
        return TopLevel.GetTopLevel(owner) is Window ownerWindow
            ? new DialogWindow(dialog, this.CreateWindow(dialog, ownerWindow), ownerWindow)
            : this.fallback.Open(dialog, owner);
    }

    /// <summary>
    /// Creates the window, whose content is set afterwards. By default it takes the size of its content and the title of the owner.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="owner">The window that owns it.</param>
    /// <returns>The window.</returns>
    protected virtual Window CreateWindow(NavigationDialog dialog, Window owner)
    {
        return new Window
        {
            Title = owner.Title,
            Icon = owner.Icon,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            CanMinimize = false,
            ShowInTaskbar = false,
            RequestedThemeVariant = owner.ActualThemeVariant,
        };
    }
}
