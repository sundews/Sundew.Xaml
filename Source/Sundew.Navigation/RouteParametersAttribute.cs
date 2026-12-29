// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RouteParametersAttribute.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;
using Sundew.Base.Identification;

/// <summary>
/// Implements <see cref="IValueIdentifiable{TValue}"/> for a partial type, so it can be written to the history and read back.
/// It is meant for the parameters of a route, and works for results and for values inside parameters and state as well.
/// A constructor parameter without a default value that cannot be <c>null</c> is required in a link.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class RouteParametersAttribute : Attribute
{
}
