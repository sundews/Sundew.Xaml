// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RouteModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Model;

/// <summary>
/// A route.
/// </summary>
/// <param name="Name">The name.</param>
/// <param name="ViewModel">The type of the view model.</param>
/// <param name="ViewModelName">The name of the view model without its namespace.</param>
/// <param name="Parameters">The type of the parameters, or <c>null</c>.</param>
/// <param name="DefaultParameters">The expression for the parameters a link leaves out.</param>
/// <param name="RequiredParameters">The names of the parameters a link cannot leave out.</param>
/// <param name="Caching">The name of the RouteCaching value.</param>
/// <param name="Creation">The expression that creates the view model, or <c>null</c> if the app does that.</param>
/// <param name="View">The view, or <c>null</c>.</param>
/// <param name="UnknownView">The view as the route names it if there is no such type, which can still be one that Razor makes.</param>
internal sealed record RouteModel(
    string Name,
    string ViewModel,
    string ViewModelName,
    string? Parameters,
    string? DefaultParameters,
    EquatableArray<string> RequiredParameters,
    string Caching,
    string? Creation,
    ViewRegistration? View,
    string? UnknownView = null);
