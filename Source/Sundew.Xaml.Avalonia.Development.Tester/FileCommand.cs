// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FileCommand.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester;

using System;
using System.Windows.Input;

/// <summary>
/// A command that acts on the file it is given.
/// </summary>
/// <param name="execute">What it does to the file.</param>
public sealed class FileCommand(Action<FileItem> execute) : ICommand
{
    /// <inheritdoc/>
    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    /// <inheritdoc/>
    public bool CanExecute(object? parameter) => parameter is FileItem;

    /// <inheritdoc/>
    public void Execute(object? parameter)
    {
        if (parameter is FileItem file)
        {
            execute(file);
        }
    }
}
