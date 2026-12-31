// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ComponentCreation.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

/// <summary>
/// Writes the expression for a view that is a Blazor component. Only the renderer creates components, so the view is what tells it to.
/// </summary>
internal static class ComponentCreation
{
    /// <summary>The name of the parameter that gets the view model.</summary>
    public const string ViewModelParameter = "ViewModel";

    /// <summary>
    /// Gets the expression, which the trimmer sees the type of the component in.
    /// </summary>
    /// <param name="type">The full name of the type of the component.</param>
    /// <returns>The code.</returns>
    public static string Get(string type)
    {
        return $"(global::Microsoft.AspNetCore.Components.RenderFragment<object>)(static viewModel => tree => {{ tree.OpenComponent<{type}>(0); tree.AddComponentParameter(1, \"{ViewModelParameter}\", viewModel); tree.CloseComponent(); }})";
    }
}
