// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HandWrittenOrderParameters.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

using System;
using Sundew.Base.Identification;

public sealed record HandWrittenOrderParameters(int OrderId, bool ReadOnly = false, string? Note = null) : IValueIdentifiable<HandWrittenOrderParameters>
{
    public ValueId Id => this.GetId(default);

    public static HandWrittenOrderParameters From(HandWrittenOrderParameters value, ValueId valueId, IFormatProvider? formatProvider)
        => new(valueId.GetScalar(value.OrderId, formatProvider), valueId.GetScalar(value.ReadOnly, formatProvider), valueId.GetScalar(value.Note!, formatProvider));

    public ValueId GetId(ValueIdOptions options)
        => ValueId.From(this, options, static (x, builder) => builder.Add(x.OrderId).Add(x.ReadOnly).Add(x.Note));
}
