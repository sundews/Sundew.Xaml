// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogInput.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using Avalonia.Input;
using Sundew.Navigation;

/// <summary>
/// Closes a dialog as its user expects.
/// </summary>
internal static class DialogInput
{
    public static async void CloseOnEscape(NavigationDialog dialog, KeyEventArgs e)
    {
        if (e is { Handled: false, Key: Key.Escape, KeyModifiers: KeyModifiers.None })
        {
            e.Handled = true;
            await dialog.CloseAsync();
        }
    }
}
