// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogInput.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Sundew.Navigation;

/// <summary>
/// Closes a dialog as its user expects: with Escape, which a cancel button of the page gets instead if it has one, and with a cancel button that does nothing else.
/// </summary>
internal static class DialogInput
{
    private const string EscapeAccessKey = "\u001B";

    /// <summary>
    /// Starts listening.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="container">What contains it.</param>
    /// <param name="isOverlay">Whether the container shares its window with the page below.</param>
    public static void Attach(NavigationDialog dialog, UIElement container, bool isOverlay)
    {
        container.KeyDown += (_, e) =>
        {
            if (e is { Handled: false, Key: Key.Escape }
                && e.KeyboardDevice.Modifiers == ModifierKeys.None
                && !AccessKeyManager.IsKeyRegistered(isOverlay ? container : PresentationSource.FromVisual(container), EscapeAccessKey))
            {
                e.Handled = true;
                Close(dialog);
            }
        };
        container.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, e) =>
        {
            if (e is { Handled: false, OriginalSource: Button { IsCancel: true, Command: null } })
            {
                e.Handled = true;
                Close(dialog);
            }
        }));
    }

    private static async void Close(NavigationDialog dialog) => await dialog.CloseAsync();
}
