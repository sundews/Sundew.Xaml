// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ModalOwner.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

/// <summary>
/// Keeps a window from being used as long as it has dialogs.
/// <see cref="Window.ShowDialog"/> does so too, but it only returns when the window is closed, and it blocks every other window of the app.
/// </summary>
internal static partial class ModalOwner
{
    private static readonly DependencyProperty DialogCountProperty = DependencyProperty.RegisterAttached("DialogCount", typeof(int), typeof(ModalOwner), new PropertyMetadata(0));

    public static void Block(Window owner)
    {
        var count = (int)owner.GetValue(DialogCountProperty);
        owner.SetValue(DialogCountProperty, count + 1);
        if (count == 0)
        {
            EnableWindow(new WindowInteropHelper(owner).Handle, false);
        }
    }

    public static void Unblock(Window owner)
    {
        var count = (int)owner.GetValue(DialogCountProperty) - 1;
        owner.SetValue(DialogCountProperty, count);
        if (count == 0)
        {
            EnableWindow(new WindowInteropHelper(owner).Handle, true);
        }
    }

    /// <summary>
    /// Gives the keyboard back to the window, without bringing the app to the front.
    /// </summary>
    /// <param name="owner">The window.</param>
    public static void Activate(Window owner)
    {
        SetActiveWindow(new WindowInteropHelper(owner).Handle);
    }

    [LibraryImport("user32.dll")]
    private static partial nint SetActiveWindow(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnableWindow(nint window, [MarshalAs(UnmanagedType.Bool)] bool enable);
}
