// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AppSessionSaver.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.Diagnostics;
using Microsoft.Maui.Controls;
using Sundew.Navigation;

/// <summary>
/// Also saves the session when its window is not seen any more, which is how an app goes to the background.
/// </summary>
internal sealed class AppSessionSaver : SessionSaver
{
    private readonly Window window;

    public AppSessionSaver(NavigationSession session, Window window)
        : base(session)
    {
        this.window = window;
        window.Stopped += this.OnStopped;
    }

    protected override void Detach()
    {
        this.window.Stopped -= this.OnStopped;
    }

    protected override void Log(Exception exception)
    {
        Trace.TraceError("The navigation session could not be saved: {0}", exception);
    }

    private void OnStopped(object? sender, EventArgs e)
    {
        this.Save();
    }
}
