// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConfirmViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester.Navigation;

using Sundew.Navigation;

/// <summary>
/// Shown as a dialog, but nothing here knows that.
/// </summary>
[Route("confirm")]
public sealed partial class ConfirmViewModel : ViewModel, IRoutable<ConfirmParameters, Confirmation>
{
    public ConfirmViewModel(ConfirmParameters parameters, INavigationScope scope, INavigator navigator)
    {
        this.Question = parameters.Question;
        this.YesCommand = new AsyncCommand(async () => await scope.CompleteAsync(new Confirmation(true)));
        this.NoCommand = new AsyncCommand(async () => await scope.CompleteAsync(new Confirmation(false)));
        this.MoreCommand = new AsyncCommand(async () => await navigator.NavigateAsync<ConfirmDetailsViewModel>());
    }

    public string Question { get; }

    [Persist]
    public string Reason
    {
        get;
        set => this.Set(ref field, value);
    } = string.Empty;

    public AsyncCommand YesCommand { get; }

    public AsyncCommand NoCommand { get; }

    public AsyncCommand MoreCommand { get; }
}
