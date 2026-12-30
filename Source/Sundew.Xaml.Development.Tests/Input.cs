// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Input.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tests;

using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

/// <summary>
/// Presses keys and buttons in the windows of the tests only, so whoever works at the computer meanwhile does not notice.
/// </summary>
internal static partial class Input
{
    private const byte AltKey = 0x12;
    private const byte LeftAltKey = 0xA4;

    /// <summary>
    /// Presses a key in the window that has the keyboard.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="alt">Whether Alt is held.</param>
    /// <returns>A task.</returns>
    public static async Task Press(Key key, bool alt = false)
    {
        var window = GetFocus();
        if (window == 0)
        {
            throw new InvalidOperationException("No window of the tests has the keyboard.");
        }

        // Messages alone leave the keys as they are.
        var code = KeyInterop.VirtualKeyFromKey(key);
        SetPressed(true);
        PostMessage(window, alt ? 0x104u : 0x100u, code, alt ? 0x20000001 : 1);
        await UI.Idle();
        SetPressed(false);
        if ((window = GetFocus()) != 0)
        {
            PostMessage(window, alt ? 0x105u : 0x101u, code, unchecked((nint)(alt ? 0xE0000001 : 0xC0000001)));
        }

        await UI.Idle();

        void SetPressed(bool isPressed)
        {
            var state = new byte[256];
            GetKeyboardState(state);
            var value = (byte)(isPressed ? 0x80 : 0);
            state[code] = value;
            if (alt)
            {
                state[AltKey] = value;
                state[LeftAltKey] = value;
            }

            SetKeyboardState(state);
        }
    }

    /// <summary>
    /// Presses the back button of the mouse in the middle of a window.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>A task.</returns>
    public static async Task PressMouseBack(Window window)
    {
        var position = (((int)window.ActualHeight / 2) << 16) | ((int)window.ActualWidth / 2);
        PostMessage(HandleOf(window), 0x20B, 0x10020, position);
        PostMessage(HandleOf(window), 0x20C, 0x10000, position);
        await UI.Idle();
    }

    public static async Task PressCloseButton(Window window)
    {
        PostMessage(HandleOf(window), 0x10, 0, 0);
        await UI.Idle();
    }

    /// <summary>
    /// Gives a window the keyboard, as far as this thread is concerned.
    /// </summary>
    /// <param name="window">The window.</param>
    public static void Activate(Window window) => SetFocus(HandleOf(window));

    public static bool IsEnabled(Window window) => IsWindowEnabled(HandleOf(window));

    private static nint HandleOf(Window window) => new WindowInteropHelper(window).Handle;

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowEnabled(nint window);

    [LibraryImport("user32.dll")]
    private static partial nint GetFocus();

    [LibraryImport("user32.dll")]
    private static partial nint SetFocus(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetKeyboardState([Out] byte[] state);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetKeyboardState(byte[] state);

    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessage(nint window, uint message, nint wParam, nint lParam);
}
