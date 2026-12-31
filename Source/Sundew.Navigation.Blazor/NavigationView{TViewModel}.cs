// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationView{TViewModel}.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor;

using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

/// <summary>
/// A view that is drawn again when its view model says that a property has changed. A part of a page with a view model of its own can be one too.
/// </summary>
/// <typeparam name="TViewModel">The type of the view model.</typeparam>
public abstract class NavigationView<TViewModel> : ComponentBase, IDisposable
    where TViewModel : class
{
    private INotifyPropertyChanged? observed;

    /// <summary>
    /// Gets or sets the view model.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public TViewModel ViewModel { get; set; } = null!;

    /// <inheritdoc/>
    public void Dispose()
    {
        this.Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        // Here and not in OnParametersSet, which a view overrides without calling this one.
        if (parameters.TryGetValue<TViewModel>(nameof(this.ViewModel), out var viewModel))
        {
            this.Observe(viewModel as INotifyPropertyChanged);
        }

        return base.SetParametersAsync(parameters);
    }

    /// <summary>
    /// Stops observing the view model.
    /// </summary>
    /// <param name="disposing"><c>true</c>, if called by <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        this.Observe(null);
    }

    private void Observe(INotifyPropertyChanged? viewModel)
    {
        if (this.observed == viewModel)
        {
            return;
        }

        if (this.observed != null)
        {
            this.observed.PropertyChanged -= this.OnViewModelPropertyChanged;
        }

        this.observed = viewModel;
        if (viewModel != null)
        {
            viewModel.PropertyChanged += this.OnViewModelPropertyChanged;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // A view model may change on another thread.
        _ = this.InvokeAsync(this.StateHasChanged);
    }
}
