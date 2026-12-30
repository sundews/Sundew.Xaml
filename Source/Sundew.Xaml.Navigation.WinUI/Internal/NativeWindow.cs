// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NativeWindow.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;

/// <summary>
/// What a dialog needs of a window that the framework does not offer.
/// </summary>
internal static partial class NativeWindow
{
    private const int OwnerIndex = -8;
    private const int CloakAttribute = 13;

    /// <summary>
    /// Keeps a window above its owner, off the taskbar, and gone when the owner is.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="owner">The owner.</param>
    public static void SetOwner(AppWindow window, AppWindow owner)
    {
        var handle = Win32Interop.GetWindowFromWindowId(window.Id);
        var ownerHandle = Win32Interop.GetWindowFromWindowId(owner.Id);
        if (nint.Size == 8)
        {
            SetWindowLongPtr(handle, OwnerIndex, ownerHandle);
        }
        else
        {
            SetWindowLong(handle, OwnerIndex, (int)ownerHandle);
        }
    }

    /// <summary>
    /// Keeps a window from being drawn while it is open already, since its content has no size before that.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="isCloaked">Whether it is not drawn.</param>
    public static void Cloak(AppWindow window, bool isCloaked)
    {
        var value = isCloaked ? 1 : 0;
        DwmSetWindowAttribute(Win32Interop.GetWindowFromWindowId(window.Id), CloakAttribute, ref value, sizeof(int));
    }

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static partial nint SetWindowLongPtr(nint window, int index, nint value);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static partial int SetWindowLong(nint window, int index, int value);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);
}
