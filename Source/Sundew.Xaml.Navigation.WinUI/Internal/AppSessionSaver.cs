// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AppSessionSaver.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.Diagnostics;
#if !SUNDEW_WINUI
using Microsoft.UI.Xaml;
#endif
using Sundew.Navigation;
#if !SUNDEW_WINUI
using Windows.ApplicationModel;
using Windows.ApplicationModel.Core;
#endif

/// <summary>
/// Also saves the session when the app goes to the background or its browser tab is hidden, which never happens to a WinUI app.
/// </summary>
internal sealed class AppSessionSaver : SessionSaver
{
#if !SUNDEW_WINUI
    private readonly Window? window;

#endif
    public AppSessionSaver(NavigationSession session)
        : base(session)
    {
#if !SUNDEW_WINUI
        CoreApplication.EnteredBackground += this.OnEnteredBackground;
        if (OperatingSystem.IsBrowser())
        {
            // Nothing goes to the background there. A tab that is hidden can be discarded, and one that is closed is hidden first.
            this.window = Window.Current;
            this.window?.VisibilityChanged += this.OnWindowVisibilityChanged;
        }
#endif
    }

    protected override void Detach()
    {
#if !SUNDEW_WINUI
        CoreApplication.EnteredBackground -= this.OnEnteredBackground;
        this.window?.VisibilityChanged -= this.OnWindowVisibilityChanged;
#endif
    }

    protected override void Log(Exception exception)
    {
        Trace.TraceError("The navigation session could not be saved: {0}", exception);
    }

#if !SUNDEW_WINUI
    private void OnEnteredBackground(object? sender, EnteredBackgroundEventArgs e)
    {
        this.Save();
    }

    private void OnWindowVisibilityChanged(object sender, WindowVisibilityChangedEventArgs e)
    {
        if (!e.Visible)
        {
            this.Save();
        }
    }
#endif
}
