// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WindowDialogPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation;

using System;
using System.Windows;
using Sundew.Navigation;
using Sundew.Xaml.Navigation.Internal;

/// <summary>
/// Shows each dialog in a modal window of its own. Where the host is not in a window of WPF, for example inside a Windows Forms app, it is shown by the fallback instead.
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
        return Window.GetWindow(owner) is { } ownerWindow
            ? new DialogWindow(dialog, this.CreateWindow(dialog, ownerWindow), ownerWindow, owner)
            : this.fallback.Open(dialog, owner);
    }

    /// <summary>
    /// Creates the window, whose content is set afterwards. By default it takes the size of its content and the title of the owner.
    /// It is not shown with <see cref="Window.ShowDialog"/>, so its <see cref="Window.DialogResult"/> cannot be set.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="owner">The window that owns it.</param>
    /// <returns>The window.</returns>
    protected virtual Window CreateWindow(NavigationDialog dialog, Window owner)
    {
        var window = new Window
        {
            Title = owner.Title,
            Icon = owner.Icon,
            FlowDirection = owner.FlowDirection,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
        };
#if NET10_0_OR_GREATER
#pragma warning disable WPF0001 // The theme is experimental.
        if (owner.ThemeMode != ThemeMode.None)
        {
            window.ThemeMode = owner.ThemeMode;
        }
#pragma warning restore WPF0001
#endif
        return window;
    }
}
