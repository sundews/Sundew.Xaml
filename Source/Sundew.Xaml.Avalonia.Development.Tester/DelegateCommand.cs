// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DelegateCommand.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester;

using System;
using System.Windows.Input;

/// <summary>
/// A command that acts on the parameter it is given, when it is a <typeparamref name="T"/>; a hold command is given the
/// data context of the element held.
/// </summary>
/// <typeparam name="T">The parameter it acts on.</typeparam>
/// <param name="execute">What it does.</param>
public sealed class DelegateCommand<T>(Action<T> execute) : ICommand
{
    /// <inheritdoc/>
    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    /// <inheritdoc/>
    public bool CanExecute(object? parameter) => parameter is T;

    /// <inheritdoc/>
    public void Execute(object? parameter)
    {
        if (parameter is T value)
        {
            execute(value);
        }
    }
}
