// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Uno.Development.Tester;

using System;
using global::Uno.UI.Hosting;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Nothing is said about the renderer here any more. Uno 7 draws this head with Vulkan on Win32 of its own
        // accord, which is what a window with a backdrop needs: the OpenGL path it used to take never cleared a see
        // through surface, so everything drawn over such a window stayed on it, a closed combo box leaving the list
        // it dropped behind.
        var host = UnoPlatformHostBuilder.Create()
            .App(() => new App())
            .UseX11()
            .UseLinuxFrameBuffer()
            .UseMacOS()
            .UseWin32()
            .Build();

        host.Run();
    }
}
