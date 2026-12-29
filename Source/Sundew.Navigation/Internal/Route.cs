// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Route.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System;
using Sundew.Base.Collections.Immutable;
using Sundew.Base.Identification;

/// <summary>
/// Binds a name to a view model type and the type of its parameters.
/// </summary>
internal abstract record Route(Id Name, Type ViewModelType, Type? ParametersType, RouteCaching Caching)
{
    public abstract bool HasFactory { get; }

    public abstract object Create(Id id, INavigationScope scope, IServiceProvider services);

    public abstract void Release(object viewModel);

    public Id CreateId(ValueId? parameters)
    {
        // Parameters that are a single value are written without a name.
        return parameters == null
            ? this.Name
            : this.Name with { Arguments = parameters.Value is ComplexValue complexValue ? NullIfEmpty(complexValue) : new Arguments(new[] { new Argument(null, parameters) }.ToValueArray()) };
    }

    private static Arguments? NullIfEmpty(ComplexValue complexValue)
    {
        return complexValue.Items.Count == 0 ? null : new Arguments(complexValue.Items);
    }
}
