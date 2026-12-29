// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DemoDialogPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester.Navigation;

using System;
using Sundew.Navigation;
using Sundew.Xaml.Navigation;

/// <summary>
/// Lets the demo switch between the two presenters while it runs.
/// </summary>
/// <param name="useOverlay">Whether the next dialog is shown in an overlay.</param>
public sealed class DemoDialogPresenter(Func<bool> useOverlay) : DialogPresenter
{
    private readonly WindowDialogPresenter windows = new();
    private readonly OverlayDialogPresenter overlays = new();

    /// <inheritdoc/>
    public override IDisposable Open(NavigationDialog dialog, NavigationHost owner)
    {
        return useOverlay() ? this.overlays.Open(dialog, owner) : this.windows.Open(dialog, owner);
    }
}
