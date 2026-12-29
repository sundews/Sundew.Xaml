// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConfirmDetailsViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester.Navigation;

using Sundew.Navigation;

/// <summary>
/// A second page inside the dialog.
/// </summary>
[Route("confirm/details")]
public sealed partial class ConfirmDetailsViewModel : ViewModel, IRoutable
{
    public ConfirmDetailsViewModel(INavigator navigator)
    {
        this.BackCommand = new AsyncCommand(async () => await navigator.GoBackAsync());
    }

    public AsyncCommand BackCommand { get; }
}
