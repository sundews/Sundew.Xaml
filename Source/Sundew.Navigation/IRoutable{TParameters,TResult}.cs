// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IRoutable{TParameters,TResult}.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using Sundew.Base.Identification;

/// <summary>
/// Marks a view model that has a route with parameters, and which gives a result to the page that opened it.
/// </summary>
/// <typeparam name="TParameters">The type of the parameters.</typeparam>
/// <typeparam name="TResult">The type of the result.</typeparam>
public interface IRoutable<TParameters, TResult> : IRoutable<TParameters>
    where TParameters : IValueIdentifiable<TParameters>
    where TResult : IValueIdentifiable<TResult>
{
}
