// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ComponentViewExtensions.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor;

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

/// <summary>
/// Adds components as views.
/// </summary>
public static class ComponentViewExtensions
{
    private const string ViewModelParameter = "ViewModel";

    /// <summary>
    /// Adds the component that shows a view model. It gets the view model as its parameter <c>ViewModel</c>, which a <see cref="NavigationView{TViewModel}"/> has.
    /// </summary>
    /// <typeparam name="TViewModel">The type of the view model.</typeparam>
    /// <typeparam name="TComponent">The type of the component.</typeparam>
    /// <param name="builder">The builder.</param>
    /// <returns>The same builder.</returns>
    public static NavigationBuilder AddComponent<TViewModel, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TComponent>(this NavigationBuilder builder)
        where TViewModel : IRoutable
        where TComponent : IComponent
    {
        // The same as what the generator writes, so that a view of a referenced assembly does not need this one.
        RenderFragment<object> view = static viewModel => tree =>
        {
            tree.OpenComponent<TComponent>(0);
            tree.AddComponentParameter(1, ViewModelParameter, viewModel);
            tree.CloseComponent();
        };
        return builder.AddView<TViewModel>(_ => view);
    }
}
