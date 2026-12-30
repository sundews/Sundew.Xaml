// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogInput.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using Microsoft.UI.Xaml.Input;
using Sundew.Navigation;
using Windows.System;

/// <summary>
/// Closes a dialog as its user expects.
/// </summary>
internal static class DialogInput
{
    public static async void CloseOnEscape(NavigationDialog dialog, KeyRoutedEventArgs e)
    {
        if (e is { Handled: false, Key: VirtualKey.Escape } && !VisualTree.IsPressed(VirtualKey.Control) && !VisualTree.IsPressed(VirtualKey.Shift) && !VisualTree.IsPressed(VirtualKey.Menu))
        {
            e.Handled = true;
            await dialog.CloseAsync();
        }
    }
}
