// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AsyncCommand.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester.Navigation;

using System;
using System.Threading.Tasks;
using System.Windows.Input;

/// <summary>
/// A command for a button that starts something asynchronous.
/// </summary>
/// <param name="execute">What it does.</param>
public sealed class AsyncCommand(Func<object?, Task> execute) : ICommand
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AsyncCommand"/> class.
    /// </summary>
    /// <param name="execute">What it does.</param>
    public AsyncCommand(Func<Task> execute)
        : this(_ => execute())
    {
    }

    /// <inheritdoc/>
    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    /// <inheritdoc/>
    public bool CanExecute(object? parameter) => true;

    /// <inheritdoc/>
    public async void Execute(object? parameter) => await execute(parameter);
}
