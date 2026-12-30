// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RecordingDialogPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.WinUI.Development.Tests.Navigation;

using System.Collections.Generic;
#if SUNDEW_WINUI
using System.Linq;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Sundew.Navigation;
#endif
using Sundew.Xaml.Navigation;

/// <summary>
/// Knows the windows it opened, since the framework does not tell.
/// </summary>
public sealed class RecordingDialogPresenter : WindowDialogPresenter
{
#if SUNDEW_WINUI
    private readonly List<Window> windows = new();

    public IReadOnlyList<Window> Windows => this.windows;

    protected override Window CreateWindow(NavigationDialog dialog, AppWindow owner)
    {
        var window = base.CreateWindow(dialog, owner);
        this.windows.Add(window);
        window.Closed += (_, _) => this.windows.Remove(window);
        return window;
    }
#endif
}
