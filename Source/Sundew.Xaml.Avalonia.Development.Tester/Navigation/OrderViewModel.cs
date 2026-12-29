// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OrderViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester.Navigation;

using System.Threading;
using System.Threading.Tasks;
using Sundew.Navigation;

/// <summary>
/// A page with parameters, state of its own, a child with state, and two requests for a result.
/// </summary>
[Route("order")]
public sealed partial class OrderViewModel : ViewModel, IRoutable<OrderParameters>, INavigationAware, IResultReceiver<PickedColor>, IResultReceiver<Confirmation>
{
    private readonly OrderParameters parameters;
    private readonly INavigator navigator;

    public OrderViewModel(OrderParameters parameters, INavigator navigator)
    {
        this.parameters = parameters;
        this.navigator = navigator;
        this.NextCommand = new AsyncCommand(async () => await this.navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(parameters.OrderId + 1)));
        this.PickColorCommand = new AsyncCommand(this.PickColorAsync);
        this.DeleteCommand = new AsyncCommand(this.DeleteAsync);
    }

    public string Title => $"Order {this.parameters.OrderId}";

    [Persist]
    public string Note
    {
        get;
        set => this.Set(ref field, value);
    } = string.Empty;

    [Persist]
    public string Color
    {
        get;
        set => this.Set(ref field, value);
    } = "Gray";

    [Persist]
    public string Answer
    {
        get;
        set => this.Set(ref field, value);
    } = "Not asked";

    /// <summary>
    /// Gets or sets a value indicating whether the page refuses to be left.
    /// </summary>
    [Persist]
    public bool IsLocked
    {
        get;
        set => this.Set(ref field, value);
    }

    [Persist]
    public OrderLinesViewModel Lines { get; } = new();

    /// <summary>
    /// Gets how the page was shown last.
    /// </summary>
    public string Shown
    {
        get;
        private set => this.Set(ref field, value);
    } = string.Empty;

    public AsyncCommand NextCommand { get; }

    public AsyncCommand PickColorCommand { get; }

    public AsyncCommand DeleteCommand { get; }

    public ValueTask<bool> CanLeaveAsync(NavigationRequest request, CancellationToken cancellationToken)
    {
        return ValueTask.FromResult(!this.IsLocked);
    }

    public void OnNavigatedTo(NavigationContext context)
    {
        this.Shown = context.Mode == NavigationMode.New ? "New" : $"{context.Mode}, {(context.WasRecreated ? "created again from the history" : "as it was")}";
    }

    public void OnNavigatedFrom(NavigationContext context)
    {
    }

    /// <summary>
    /// Gets the color if the app was closed while the picker was open, when nothing waits for it any more.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="result">The result.</param>
    public void OnResult(ResultRequest request, PickedColor result)
    {
        this.Color = result.Name;
    }

    /// <summary>
    /// Gets the answer if the app was closed while the dialog was open.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="result">The result.</param>
    public void OnResult(ResultRequest request, Confirmation result)
    {
        this.Answer = result.IsConfirmed ? "Yes, after a restart" : "No, after a restart";
    }

    private async Task PickColorAsync()
    {
        if (await this.navigator.NavigateForResultAsync<ColorViewModel, ColorParameters, PickedColor>(new ColorParameters(this.Color)) is NavigationResult<PickedColor>.Completed completed)
        {
            this.Color = completed.Result.Name;
        }
    }

    private async Task DeleteAsync()
    {
        this.Answer = await this.navigator.ShowDialogAsync<ConfirmViewModel, ConfirmParameters, Confirmation>(new ConfirmParameters($"Delete order {this.parameters.OrderId}?")) switch
        {
            NavigationResult<Confirmation>.Completed { Result.IsConfirmed: true } => "Yes",
            NavigationResult<Confirmation>.Completed => "No",
            NavigationResult<Confirmation>.Cancelled => "Closed without an answer",
            NavigationResult<Confirmation>.NotShown => "Not shown",
        };
    }
}
