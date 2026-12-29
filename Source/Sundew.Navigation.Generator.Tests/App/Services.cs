// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Services.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

using System;
using System.Collections.Generic;

public sealed class Services : IServiceProvider, IOrderService
{
    public List<Type> Requested { get; } = new();

    public object? GetService(Type serviceType)
    {
        this.Requested.Add(serviceType);
        return serviceType == typeof(IOrderService) ? this : null;
    }

    public string GetTitle(int orderId) => $"Order {orderId}";
}
