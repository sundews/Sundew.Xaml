// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LockedViewModel.cs" company="Sundews">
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
/// Refuses to be left until it is unlocked.
/// </summary>
/// <param name="parameters">The parameters.</param>
[Route("locked", View = typeof(ConfirmDetailsView))]
public sealed class LockedViewModel(ConfirmParameters parameters) : IRoutable<ConfirmParameters, Confirmation>, INavigationAware
{
    public string Question { get; } = parameters.Question;

    public bool IsLocked { get; set; } = true;

    public ValueTask<bool> CanLeaveAsync(NavigationRequest request, CancellationToken cancellationToken) => ValueTask.FromResult(!this.IsLocked);

    public void OnNavigatedTo(NavigationContext context)
    {
    }

    public void OnNavigatedFrom(NavigationContext context)
    {
    }
}
