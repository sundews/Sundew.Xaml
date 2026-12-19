// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WindowsPressAndHold.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions.Internal;

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Avalonia.Controls;

/// <summary>
/// Turns off the press and hold of Windows for a window: the square it draws under a finger or a pen held still, which
/// tells that lifting it now is a right click.
/// </summary>
/// <remarks>
/// In the unified mode a hold belongs to the element held, for its tooltip or its hold command, and no menu follows, so the
/// square would promise what does not come. It is a property of the window, so it is counted per window and given back
/// when the last root in the window that turned it off lets go. Elsewhere than on Windows, nothing is done.
/// </remarks>
internal static class WindowsPressAndHold
{
    private const string TabletPenServiceProperty = "MicrosoftTabletPenServiceProperty";
    private const nint DisablePressAndHold = 0x1;
    private static readonly Dictionary<nint, int> TurnedOff = [];

    /// <summary>
    /// Turns press and hold off for the window of <paramref name="topLevel"/>.
    /// </summary>
    /// <param name="topLevel">The window, or another top level.</param>
    /// <returns>What gives it back when disposed, or <see langword="null"/> when it is not a window of Windows.</returns>
    public static IDisposable? TurnOff(TopLevel topLevel)
    {
        if (!OperatingSystem.IsWindows() || topLevel.TryGetPlatformHandle() is not { HandleDescriptor: "HWND", Handle: var window })
        {
            return null;
        }

        TurnedOff.TryGetValue(window, out var count);
        if (count == 0)
        {
            SetPropW(window, TabletPenServiceProperty, DisablePressAndHold);
        }

        TurnedOff[window] = count + 1;
        return new Restorer(window);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetPropW(nint window, string name, nint data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint RemovePropW(nint window, string name);

    private sealed class Restorer(nint window) : IDisposable
    {
        private bool isDisposed;

        public void Dispose()
        {
            if (this.isDisposed)
            {
                return;
            }

            this.isDisposed = true;
            var count = TurnedOff[window] - 1;
            if (count > 0)
            {
                TurnedOff[window] = count;
                return;
            }

            TurnedOff.Remove(window);
            RemovePropW(window, TabletPenServiceProperty);
        }
    }
}
