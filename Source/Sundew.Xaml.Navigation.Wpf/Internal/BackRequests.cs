// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BackRequests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using Sundew.Navigation;

/// <summary>
/// Turns <see cref="NavigationCommands.BrowseBack"/> into going back, as long as there is something to go back to.
/// It has the keys Alt+Left, Windows sends it for the back button of a mouse and the back key of a keyboard, and an app can give it to a button.
/// </summary>
internal sealed class BackRequests : IDisposable
{
    private readonly NavigationSession session;
    private readonly UIElement root;
    private readonly CommandBinding commandBinding;

    public BackRequests(UIElement root, NavigationSession session)
    {
        this.root = root;
        this.session = session;

        // On the root, so it works wherever the keyboard is. What the app has bound there itself goes first.
        this.commandBinding = new CommandBinding(NavigationCommands.BrowseBack, this.OnExecuted, this.OnCanExecute);
        root.CommandBindings.Add(this.commandBinding);
        session.PropertyChanged += this.OnSessionPropertyChanged;
    }

    public void Dispose()
    {
        this.session.PropertyChanged -= this.OnSessionPropertyChanged;
        this.root.CommandBindings.Remove(this.commandBinding);
    }

    private void OnSessionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Buttons with the command only ask again after input otherwise, and the page can change long after that.
        CommandManager.InvalidateRequerySuggested();
    }

    private void OnCanExecute(object sender, CanExecuteRoutedEventArgs e)
    {
        // The command also has the Backspace key, with which one would leave a page by accident.
        if (this.session.CanGoBack && !Keyboard.IsKeyDown(Key.Back))
        {
            e.CanExecute = true;
            e.Handled = true;
        }
    }

    private async void OnExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        await this.session.GoBackAsync();
    }
}
