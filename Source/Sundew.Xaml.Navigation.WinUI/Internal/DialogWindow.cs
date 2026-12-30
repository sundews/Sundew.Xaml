// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogWindow.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Sundew.Navigation;
using Windows.Foundation;
using Windows.Graphics;

/// <summary>
/// The window of a dialog.
/// </summary>
internal sealed partial class DialogWindow : IDisposable
{
    private readonly NavigationDialog dialog;
    private readonly Window window;
    private readonly AppWindow owner;
    private readonly NavigationHost host;
    private readonly DialogWindowContent content = new();
    private bool isClosed;
    private bool isPlaced;

    public DialogWindow(NavigationDialog dialog, Window window, AppWindow owner, NavigationHost ownerHost)
    {
        this.dialog = dialog;
        this.window = window;
        this.owner = owner;
        this.host = new NavigationHost { Navigator = dialog.Navigator, ViewTemplateSelector = ownerHost.FindViewTemplateSelector() };
        this.content.RequestedTheme = ownerHost.ActualTheme;
        this.content.Children.Add(this.host);
        this.content.KeyDown += (_, e) => DialogInput.CloseOnEscape(dialog, e);
        this.host.Loaded += this.OnHostLoaded;
        this.content.WantedSizeChanged += this.OnWantedSizeChanged;
        var workArea = DisplayArea.GetFromWindowId(owner.Id, DisplayAreaFallback.Nearest).WorkArea;
        var scale = ownerHost.XamlRoot.RasterizationScale;
        this.content.MaximumSize = new Size(workArea.Width * 0.9 / scale, workArea.Height * 0.9 / scale);
        window.Content = this.content;
        window.AppWindow.Closing += this.OnClosing;
        window.Closed += this.OnClosed;
        window.AppWindow.Destroying += this.OnDestroying;

        NativeWindow.SetOwner(window.AppWindow, owner);
        if (window.AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsModal = true;
        }

        // On the display of the owner from the start, so it has the scale of that one.
        window.AppWindow.Move(owner.Position);
        NativeWindow.Cloak(window.AppWindow, true);

        // Only this disables the owner, and only this gives the keyboard to the window.
        window.AppWindow.Show();
        window.Activate();
    }

    public void Dispose()
    {
        if (!this.isClosed)
        {
            this.isClosed = true;
            this.window.Close();
        }
    }

    private void OnHostLoaded(object sender, RoutedEventArgs e)
    {
        // It listens to this itself, so it has its page by now.
        this.host.FocusPage();
    }

    private void OnWantedSizeChanged(Size size)
    {
        // Not in the middle of the layout that found the size.
        UIThread.Post(() => this.Resize(size));
    }

    private void Resize(Size size)
    {
        if (this.isClosed)
        {
            return;
        }

        var scale = this.content.XamlRoot.RasterizationScale;
        var appWindow = this.window.AppWindow;
        appWindow.ResizeClient(new SizeInt32((int)Math.Ceiling(size.Width * scale), (int)Math.Ceiling(size.Height * scale)));
        if (!this.isPlaced)
        {
            this.isPlaced = true;
            appWindow.Move(new PointInt32(
                this.owner.Position.X + ((this.owner.Size.Width - appWindow.Size.Width) / 2),
                this.owner.Position.Y + ((this.owner.Size.Height - appWindow.Size.Height) / 2)));
            NativeWindow.Cloak(appWindow, false);
        }
    }

    private async void OnClosing(AppWindow sender, AppWindowClosingEventArgs e)
    {
        // Only its user closes it this way. A dialog that goes down with the app stays open in the session, so it is there again after a restart.
        if (!this.isClosed)
        {
            e.Cancel = true;
            await this.dialog.CloseAsync();
        }
    }

    private void OnDestroying(AppWindow sender, object args)
    {
        // Windows takes it down together with its owner. The framework does not notice, so the app would never end,
        // and it would crash if the window was closed after this.
        this.Dispose();
    }

    private void OnClosed(object sender, WindowEventArgs e)
    {
        this.isClosed = true;
    }
}
