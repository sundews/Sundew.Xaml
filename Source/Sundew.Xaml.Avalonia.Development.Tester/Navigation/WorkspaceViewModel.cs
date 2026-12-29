// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WorkspaceViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester.Navigation;

using Sundew.Navigation;

/// <summary>
/// A page with a navigator per tab. Back goes to the tab that is shown.
/// </summary>
[Route("workspace")]
public sealed partial class WorkspaceViewModel : ViewModel, IRoutable, INavigationAware
{
    public WorkspaceViewModel(INavigationScope scope)
    {
        this.First = scope.CreateNavigator("first");
        this.Second = scope.CreateNavigator("second");
        this.UpdateBack();
    }

    public INavigator First { get; }

    public INavigator Second { get; }

    [Persist]
    public int SelectedTab
    {
        get;
        set
        {
            this.Set(ref field, value);
            this.UpdateBack();
        }
    }

    public System.Threading.Tasks.ValueTask<bool> CanLeaveAsync(NavigationRequest request, System.Threading.CancellationToken cancellationToken)
    {
        return System.Threading.Tasks.ValueTask.FromResult(true);
    }

    public async void OnNavigatedTo(NavigationContext context)
    {
        if (this.First.Current == null)
        {
            await this.First.NavigateAsync<OrdersViewModel>();
        }

        if (this.Second.Current == null)
        {
            await this.Second.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(2001));
        }
    }

    public void OnNavigatedFrom(NavigationContext context)
    {
    }

    private void UpdateBack()
    {
        this.First.HandlesBack = this.SelectedTab == 0;
        this.Second.HandlesBack = this.SelectedTab == 1;
    }
}
