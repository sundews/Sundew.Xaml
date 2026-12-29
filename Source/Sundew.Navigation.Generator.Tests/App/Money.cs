// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Money.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

[RouteParameters]
public readonly partial record struct Money(decimal Amount, string Currency = "CHF");
