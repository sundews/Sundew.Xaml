// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CancelViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tests.Navigation;

using System.Windows.Controls;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;

/// <summary>
/// A page with the buttons that WPF gives Enter and Escape to.
/// </summary>
[Route("cancel")]
public sealed class CancelViewModel : IRoutable<ConfirmParameters, Confirmation>
{
    public CancelViewModel(ConfirmParameters parameters, INavigationScope scope)
    {
        this.Question = parameters.Question;
        this.AcceptCommand = new AsyncCommand(async () => await scope.CompleteAsync(new Confirmation(true)));
        this.RejectCommand = new AsyncCommand(async () => await scope.CompleteAsync(new Confirmation(false)));
    }

    public string Question { get; }

    public AsyncCommand AcceptCommand { get; }

    public AsyncCommand RejectCommand { get; }

    /// <summary>
    /// Creates the view.
    /// </summary>
    /// <param name="hasCommand">Whether the cancel button has a command.</param>
    /// <returns>The view.</returns>
    public static UserControl CreateView(bool hasCommand)
    {
        var accept = new Button { Name = "Accept", Content = "Accept", IsDefault = true };
        accept.SetBinding(Button.CommandProperty, nameof(AcceptCommand));
        var cancel = new Button { Name = "Cancel", Content = "Cancel", IsCancel = true };
        if (hasCommand)
        {
            cancel.SetBinding(Button.CommandProperty, nameof(RejectCommand));
        }

        return new UserControl { Content = new StackPanel { Children = { new TextBox { Name = "Text" }, accept, cancel } } };
    }
}
