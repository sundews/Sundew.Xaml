// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Address.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

[RouteParameters]
public sealed partial record Address(string Street)
{
    public string? City { get; init; }

    public string Description => $"{this.Street}, {this.City}";
}
