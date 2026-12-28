// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IRoutable{TParameters}.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using Sundew.Base.Identification;

/// <summary>
/// Marks a view model that has a route with parameters.
/// </summary>
/// <typeparam name="TParameters">The type of the parameters. They are part of the history, so they have to be written to and read from a <see cref="ValueId"/>.</typeparam>
public interface IRoutable<TParameters> : IRoutable
    where TParameters : IValueIdentifiable<TParameters>
{
}
