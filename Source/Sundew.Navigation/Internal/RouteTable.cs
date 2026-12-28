// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RouteTable.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System;
using System.Collections.Generic;
using Sundew.Base.Identification;

internal sealed class RouteTable
{
    private readonly Dictionary<string, Route> routesByName = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, Route> routesByViewModel = new();

    public RouteTable(IEnumerable<Route> routes)
    {
        foreach (var route in routes)
        {
            this.routesByName.Add(GetName(route.Name), route);
            this.routesByViewModel.Add(route.ViewModelType, route);
        }
    }

    public static string GetName(Id id)
    {
        return new Id(id.Source, id.Path).ToString();
    }

    public Route? Find(Id id)
    {
        return this.routesByName.GetValueOrDefault(GetName(id));
    }

    public Route Get(Type viewModelType, Type? parametersType)
    {
        if (!this.routesByViewModel.TryGetValue(viewModelType, out var route))
        {
            throw new InvalidOperationException($"There is no route for {viewModelType}.");
        }

        return route.ParametersType == parametersType
            ? route
            : throw new InvalidOperationException($"The route {route.Name} takes {(route.ParametersType == null ? "no parameters" : $"parameters of the type {route.ParametersType}")}.");
    }
}
