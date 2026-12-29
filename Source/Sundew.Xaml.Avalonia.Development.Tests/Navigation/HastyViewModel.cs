// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HastyViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tests.Navigation;

using System.Threading;
using System.Threading.Tasks;
using Sundew.Navigation;
using Sundew.Xaml.Avalonia.Development.Tester.Navigation;

/// <summary>
/// Knows the answer before it is shown.
/// </summary>
/// <param name="parameters">The parameters.</param>
/// <param name="scope">The scope.</param>
[Route("hasty", View = typeof(ConfirmDetailsView))]
public sealed class HastyViewModel(ConfirmParameters parameters, INavigationScope scope) : IRoutable<ConfirmParameters, Confirmation>, INavigationAware
{
    public string Question { get; } = parameters.Question;

    public ValueTask<bool> CanLeaveAsync(NavigationRequest request, CancellationToken cancellationToken) => ValueTask.FromResult(true);

    public async void OnNavigatedTo(NavigationContext context)
    {
        await scope.CompleteAsync(new Confirmation(true));
    }

    public void OnNavigatedFrom(NavigationContext context)
    {
    }
}
