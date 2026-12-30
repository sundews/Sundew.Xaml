// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AppSessionSaver.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.Diagnostics;
using System.Windows;
using Sundew.Navigation;

/// <summary>
/// Also saves the session when the user signs out or shuts Windows down, which can end the process before its windows are closed.
/// </summary>
internal sealed class AppSessionSaver : SessionSaver
{
    private readonly Application? application;

    public AppSessionSaver(NavigationSession session)
        : base(session)
    {
        // A window can have a thread of its own, and only that of the app may listen to it.
        if (Application.Current is { } current && current.CheckAccess())
        {
            this.application = current;
            current.SessionEnding += this.OnSessionEnding;
        }
    }

    protected override void Detach()
    {
        this.application?.SessionEnding -= this.OnSessionEnding;
    }

    protected override void Log(Exception exception)
    {
        Trace.TraceError("The navigation session could not be saved: {0}", exception);
    }

    private void OnSessionEnding(object sender, SessionEndingCancelEventArgs e)
    {
        this.Save();
    }
}
