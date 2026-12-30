// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigatorConnection.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.ComponentModel;
using Microsoft.Maui.Controls;
using Sundew.Navigation;
using NavigationPage = Sundew.Navigation.NavigationPage;

/// <summary>
/// Follows a navigator for as long as its host is in a window.
/// </summary>
/// <remarks>
/// Being in a window is what counts, not being loaded: a page below another one or below a dialog is not loaded on every platform, but it still is where its dialogs belong.
/// </remarks>
/// <param name="host">The host.</param>
/// <param name="getNavigator">Gets the navigator of the host.</param>
/// <param name="show">Shows a page, or nothing. The mode is <c>null</c> if nobody navigated.</param>
internal sealed class NavigatorConnection(VisualElement host, Func<INavigator?> getNavigator, Action<NavigationPage?, NavigationMode?> show)
{
    private INavigator? navigator;
    private Window? window;
    private NavigationPage? page;
    private SessionSaver? sessionSaver;

    /// <summary>
    /// Connects to the navigator in the window, or leaves both. Called when one of them has changed.
    /// </summary>
    public void Update()
    {
        var newNavigator = getNavigator();
        if (this.window == host.Window && this.navigator == newNavigator)
        {
            return;
        }

        this.Disconnect();
        if (host.Window is { } newWindow)
        {
            this.Connect(newWindow, newNavigator);
        }
    }

    private void Connect(Window newWindow, INavigator? newNavigator)
    {
        this.window = newWindow;
        this.navigator = newNavigator;
        newWindow.Destroying += this.OnWindowDestroying;
        if (newNavigator == null)
        {
            this.Show(null, null);
            return;
        }

        newNavigator.Navigated += this.OnNavigated;
        newNavigator.PropertyChanged += this.OnNavigatorPropertyChanged;
        if (newNavigator.Session.Navigator == newNavigator)
        {
            this.sessionSaver = new AppSessionSaver(newNavigator.Session, newWindow);
        }

        this.Show(newNavigator.CurrentPage, null);
    }

    private void Disconnect()
    {
        if (this.window == null)
        {
            return;
        }

        this.window.Destroying -= this.OnWindowDestroying;
        this.window = null;
        if (this.navigator != null)
        {
            this.navigator.Navigated -= this.OnNavigated;
            this.navigator.PropertyChanged -= this.OnNavigatorPropertyChanged;
            this.navigator = null;
        }

        this.LeavePage();
        this.sessionSaver?.Dispose();
        this.sessionSaver = null;
    }

    private void OnWindowDestroying(object? sender, EventArgs e)
    {
        // The host stays in the window it goes down with.
        this.Disconnect();

        // An app can also open the same window again, as it may on Android when the activity was destroyed.
        ((Window)sender!).Created += this.OnWindowCreated;
    }

    private void OnWindowCreated(object? sender, EventArgs e)
    {
        ((Window)sender!).Created -= this.OnWindowCreated;
        this.Update();
    }

    private void OnNavigated(object? sender, NavigatedEventArgs e)
    {
        this.Show(this.navigator?.CurrentPage, e.Mode);
    }

    private void OnNavigatorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // A session that could not be restored leaves no page. Any other change is followed by Navigated, which tells how to get there.
        if (e.PropertyName == nameof(INavigator.CurrentPage) && this.navigator?.CurrentPage == null)
        {
            this.Show(null, null);
        }
    }

    private void Show(NavigationPage? newPage, NavigationMode? mode)
    {
        if (this.page != newPage)
        {
            this.LeavePage();
        }

        show(newPage, mode);
        this.page = newPage;
        if (newPage != null)
        {
            newPage.Host = host;
        }
    }

    private void LeavePage()
    {
        if (ReferenceEquals(this.page?.Host, host))
        {
            this.page.Host = null;
        }

        this.page = null;
    }
}
