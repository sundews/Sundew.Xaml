// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StubbornViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Development.Tests.Navigation;

using System;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;

/// <summary>
/// Can be opened, but not restored.
/// </summary>
[Route("stubborn", View = typeof(ConfirmDetailsView))]
public sealed class StubbornViewModel : IRoutable, INavigationAware
{
    public ValueTask<bool> CanLeaveAsync(NavigationRequest request, CancellationToken cancellationToken) => ValueTask.FromResult(true);

    public void OnNavigatedTo(NavigationContext context)
    {
        if (context.Mode == NavigationMode.Restored)
        {
            throw new InvalidOperationException("Not again");
        }
    }

    public void OnNavigatedFrom(NavigationContext context)
    {
    }
}
