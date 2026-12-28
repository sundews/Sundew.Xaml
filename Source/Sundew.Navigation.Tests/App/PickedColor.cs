// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PickedColor.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests.App;

using System;
using Sundew.Base.Identification;

public sealed record PickedColor(string Name) : IValueIdentifiable<PickedColor>
{
    public ValueId Id => this.GetId(default);

    public static PickedColor From(PickedColor value, ValueId valueId, IFormatProvider? formatProvider)
        => new(valueId.GetScalar(value.Name, formatProvider));

    public ValueId GetId(ValueIdOptions options)
        => ValueId.From(this, options, static (x, builder) => builder.Add(x.Name));
}
