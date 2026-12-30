// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PagePresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using Microsoft.Maui;
using Microsoft.Maui.Controls;
using NavigationPage = Sundew.Navigation.NavigationPage;

/// <summary>
/// Holds a view while it is shown. The transition fades this, so what an app sets on its view stays as it is.
/// </summary>
internal sealed class PagePresenter : ContentView
{
    private readonly NavigationPage page;

    public PagePresenter(NavigationPage page)
    {
        this.page = page;
        this.SafeAreaEdges = SafeAreaEdges.None;
    }

    /// <summary>
    /// Lets go of the view after it was taken off the screen.
    /// </summary>
    public void Release()
    {
        if (!ReferenceEquals(this.page.View, this.Content))
        {
            // Nobody shows it again. MAUI only does this by itself for the pages of a navigation page.
            this.DisconnectHandlers();
        }

        this.Content = null;
    }
}
