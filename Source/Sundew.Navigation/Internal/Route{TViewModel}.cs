// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Route{TViewModel}.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System;
using Sundew.Base.Identification;

internal sealed record Route<TViewModel>(Id Name, RouteCaching Caching, Func<INavigationScope, IServiceProvider, TViewModel>? Factory, Action<TViewModel>? Releaser)
    : Route(Name, typeof(TViewModel), null, Caching)
    where TViewModel : IRoutable
{
    public override bool HasFactory => this.Factory != null;

    public override object Create(Id id, INavigationScope scope, IServiceProvider services)
    {
        return this.Factory!(scope, services);
    }

    public override void Release(object viewModel)
    {
        RouteRelease.Release((TViewModel)viewModel, this.Releaser);
    }
}
