// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ScreenInsets.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using Microsoft.UI.Xaml;
#if !SUNDEW_WINUI
using Windows.UI.ViewManagement;
#endif

/// <summary>
/// The space that the system bars and the keyboard of a phone take. A window has none.
/// </summary>
internal sealed class ScreenInsets : IDisposable
{
    private readonly Action changed;

    public ScreenInsets(Action changed)
    {
        this.changed = changed;
#if !SUNDEW_WINUI
        if (IsPhone)
        {
            ApplicationView.GetForCurrentView().VisibleBoundsChanged += this.OnVisibleBoundsChanged;
            InputPane.GetForCurrentView().Showing += this.OnInputPaneChanged;
            InputPane.GetForCurrentView().Hiding += this.OnInputPaneChanged;
        }
#endif
    }

    public Thickness Value
    {
        get
        {
#if !SUNDEW_WINUI
            if (IsPhone && Window.Current is { } window)
            {
                var screen = window.Bounds;
                var visible = ApplicationView.GetForCurrentView().VisibleBounds;
                var keyboard = InputPane.GetForCurrentView().OccludedRect.Height;
                return new Thickness(
                    Math.Max(0, visible.Left - screen.Left),
                    Math.Max(0, visible.Top - screen.Top),
                    Math.Max(0, screen.Right - visible.Right),
                    Math.Max(Math.Max(0, screen.Bottom - visible.Bottom), keyboard));
            }
#endif
            return default;
        }
    }

#if !SUNDEW_WINUI
    private static bool IsPhone => OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();
#endif

    public void Dispose()
    {
#if !SUNDEW_WINUI
        if (IsPhone)
        {
            ApplicationView.GetForCurrentView().VisibleBoundsChanged -= this.OnVisibleBoundsChanged;
            InputPane.GetForCurrentView().Showing -= this.OnInputPaneChanged;
            InputPane.GetForCurrentView().Hiding -= this.OnInputPaneChanged;
        }
#endif
    }

#if !SUNDEW_WINUI
    private void OnVisibleBoundsChanged(ApplicationView sender, object args)
    {
        this.changed();
    }

    private void OnInputPaneChanged(InputPane sender, InputPaneVisibilityEventArgs args)
    {
        this.changed();
    }
#endif
}
