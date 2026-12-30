// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Input.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.WinUI.Development.Tests;

using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Windows.System;
#if !SUNDEW_WINUI
using System.Collections;
using System.Linq;
using System.Reflection;
using Windows.UI.Input.Preview.Injection;
#endif

/// <summary>
/// Presses keys and buttons in the window of the tests only, so whoever works at the computer meanwhile does not notice.
/// </summary>
internal static partial class Input
{
    private const uint KeyDown = 0x100;
    private const uint KeyUp = 0x101;
    private const uint SystemKeyDown = 0x104;
    private const uint SystemKeyUp = 0x105;

    public static async Task Press(Window owner, VirtualKey key, bool alt = false)
    {
#if SUNDEW_WINUI
        // A child window for the content gets the keys, and a dialog has a window of its own.
        var window = GetFocus();
        if (window == 0)
        {
            throw new InvalidOperationException("No window of the tests has the keyboard.");
        }
#else
        // Uno gives its windows numbers of their own in WindowNative.
        var window = ((global::Uno.UI.NativeElementHosting.Win32NativeWindow)global::Uno.UI.Xaml.WindowHelper.GetNativeWindow(owner)!).Hwnd;
#endif

        var state = new byte[256];
        GetKeyboardState(state);
        if (alt)
        {
            state[(int)VirtualKey.Menu] = 0x80;
            state[(int)VirtualKey.LeftMenu] = 0x80;
            SetKeyboardState(state);
        }

        SendMessage(window, alt ? SystemKeyDown : KeyDown, (nint)key, alt ? 0x20000001 : 1);
        SendMessage(window, alt ? SystemKeyUp : KeyUp, (nint)key, unchecked((nint)(alt ? 0xE0000001 : 0xC0000001)));
        if (alt)
        {
            state[(int)VirtualKey.Menu] = 0;
            state[(int)VirtualKey.LeftMenu] = 0;
            SetKeyboardState(state);
        }

        await UI.Idle();
    }

#if !SUNDEW_WINUI
    // WinUI only takes a real mouse, and that would click on whatever is below it.
    public static async Task PressMouseBack()
    {
        // The injector of Uno works in the first window that was opened, unless it is told otherwise.
        const BindingFlags Internal = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
        var injector = InputInjector.TryCreate()!;
        var target = ((IEnumerable)typeof(InputInjector).GetField("_inputManagers", Internal)!.GetValue(null)!).Cast<object>().Last();
        object?[] arguments = [null];
        target.GetType().GetMethod("TryGetTarget")!.Invoke(target, arguments);
        typeof(InputInjector).GetField("_target", Internal)!.SetValue(injector, arguments[0]);
        injector.InjectMouseInput([new InjectedInputMouseInfo { DeltaX = 100, DeltaY = 200, MouseOptions = InjectedInputMouseOptions.Move }]);
        injector.InjectMouseInput([new InjectedInputMouseInfo { MouseData = 1, MouseOptions = InjectedInputMouseOptions.XDown }]);
        injector.InjectMouseInput([new InjectedInputMouseInfo { MouseData = 1, MouseOptions = InjectedInputMouseOptions.XUp }]);
        await UI.Idle();
    }
#endif

    public static void PressCloseButton(Window window)
    {
        SendMessage(WinRT.Interop.WindowNative.GetWindowHandle(window), 0x10, 0, 0);
    }

    public static bool IsEnabled(Window window) => IsWindowEnabled(WinRT.Interop.WindowNative.GetWindowHandle(window));

    public static nint OwnerOf(Window window) => GetWindow(WinRT.Interop.WindowNative.GetWindowHandle(window), 4);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowEnabled(nint window);

    [LibraryImport("user32.dll")]
    private static partial nint GetWindow(nint window, uint command);

    [LibraryImport("user32.dll")]
    private static partial nint GetFocus();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetKeyboardState([Out] byte[] state);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetKeyboardState(byte[] state);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    private static partial nint SendMessage(nint window, uint message, nint wParam, nint lParam);
}
