// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Route{TViewModel,TParameters}.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System;
using System.Globalization;
using Sundew.Base.Collections.Immutable;
using Sundew.Base.Identification;

internal sealed record Route<TViewModel, TParameters>(
    Id Name,
    TParameters DefaultParameters,
    RouteCaching Caching,
    Func<TParameters, INavigationScope, IServiceProvider, TViewModel> Factory,
    Action<TViewModel>? Releaser)
    : Route(Name, typeof(TViewModel), typeof(TParameters), Caching)
    where TViewModel : IRoutable<TParameters>
    where TParameters : IValueIdentifiable<TParameters>
{
    public override object Create(Id id, INavigationScope scope, IServiceProvider services)
    {
        TParameters parameters;
        try
        {
            parameters = TParameters.From(this.DefaultParameters, GetParameters(id), CultureInfo.InvariantCulture);
        }
        catch (Exception exception) when (exception is FormatException or OverflowException)
        {
            throw new InvalidParametersException(id, exception);
        }

        return this.Factory(parameters, scope, services);
    }

    public override void Release(object viewModel)
    {
        RouteRelease.Release((TViewModel)viewModel, this.Releaser);
    }

    private static ValueId GetParameters(Id id)
    {
        return id.Arguments switch
        {
            null => new ValueId(null, new ComplexValue(Array.Empty<Argument>().ToValueArray())),
            { Items: [{ Name: null } single] } => single.ValueId,
            var arguments => new ValueId(null, new ComplexValue(arguments.Items)),
        };
    }
}
