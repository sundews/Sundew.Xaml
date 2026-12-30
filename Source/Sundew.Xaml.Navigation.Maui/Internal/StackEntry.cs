// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StackEntry.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using Microsoft.Maui.Controls;
using Sundew.Base.Identification;
using NavigationPage = Sundew.Navigation.NavigationPage;

/// <summary>
/// The page on the stack of MAUI for an entry of the history.
/// </summary>
internal sealed class StackEntry
{
    private NavigationPage? page;
    private VisualElement? view;

    public StackEntry(InstanceId key, HostedPage? container = null)
    {
        this.Key = key;
        this.Container = container ?? new HostedPage();
    }

    public InstanceId Key { get; }

    /// <summary>
    /// Gets the page on the stack: the view itself if that is a page, otherwise one around it.
    /// </summary>
    public Page Container { get; private set; }

    /// <summary>
    /// Gets the view whose view model is gone, because the page was not kept in the cache.
    /// </summary>
    public VisualElement? FormerView => this.IsKept ? null : this.view;

    /// <summary>
    /// Gets a value indicating whether the page is in the cache of the navigator, or is the current one.
    /// </summary>
    public bool IsKept => this.view != null && ReferenceEquals(this.page?.View, this.view);

    public void SetView(NavigationPage newPage, VisualElement newView)
    {
        this.page = newPage;
        if (this.view == newView)
        {
            return;
        }

        this.view = newView;
        if (newView is Page newContainer)
        {
            this.Container = newContainer;
            return;
        }

        if (this.Container is not HostedPage hostedPage)
        {
            this.Container = hostedPage = new HostedPage();
        }

        hostedPage.View = (View)newView;
    }

    /// <summary>
    /// Lets go of a view whose view model is gone.
    /// </summary>
    public void ReleaseFormerView()
    {
        if (this.IsKept || this.view == null)
        {
            return;
        }

        this.page = null;
        this.view = null;
        if (this.Container is HostedPage hostedPage)
        {
            hostedPage.View = null;
        }
        else
        {
            this.Container = new HostedPage();
        }
    }
}
