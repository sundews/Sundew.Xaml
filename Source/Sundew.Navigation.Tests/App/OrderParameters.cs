// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OrderParameters.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests.App;

using System;
using Sundew.Base.Identification;

public sealed record OrderParameters(int OrderId, bool ReadOnly = false) : IValueIdentifiable<OrderParameters>
{
    public ValueId Id => this.GetId(default);

    public static OrderParameters From(OrderParameters value, ValueId valueId, IFormatProvider? formatProvider)
        => new(valueId.GetScalar(value.OrderId, formatProvider), valueId.GetScalar(value.ReadOnly, formatProvider));

    public ValueId GetId(ValueIdOptions options)
        => ValueId.From(this, options, static (x, builder) => builder.Add(x.OrderId).Add(x.ReadOnly));
}
