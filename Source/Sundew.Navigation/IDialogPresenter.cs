// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IDialogPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System.Threading.Tasks;

/// <summary>
/// Shows dialogs, for example in a window or an overlay. Each host brings its own.
/// </summary>
public interface IDialogPresenter
{
    /// <summary>
    /// Shows the dialog. A presenter that lets the user close the container calls <see cref="NavigationDialog.CloseAsync"/> for it, and leaves the closing to <see cref="CloseAsync"/>.
    /// </summary>
    /// <param name="dialog">The dialog, whose navigator the container shows.</param>
    /// <returns>A task that completes when the dialog is open, not when it is closed.</returns>
    ValueTask ShowAsync(NavigationDialog dialog);

    /// <summary>
    /// Takes the dialog away. Called once for each dialog that was shown.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns>A task that completes when the dialog is gone.</returns>
    ValueTask CloseAsync(NavigationDialog dialog);
}
