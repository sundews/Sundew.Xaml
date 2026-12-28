// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IResultReceiver{TResult}.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using Sundew.Base.Identification;

/// <summary>
/// Implemented by a view model that opens pages or dialogs for a result, and wants the result even if the app was closed while the page was open.
/// The awaited task is gone in that case, so the result is delivered here instead. While the task is there, it gets the result and this is not called.
/// </summary>
/// <typeparam name="TResult">The type of the result.</typeparam>
public interface IResultReceiver<TResult>
    where TResult : IValueIdentifiable<TResult>
{
    /// <summary>
    /// Called with the result, after the view model was navigated to.
    /// </summary>
    /// <param name="request">The request, which tells what was opened.</param>
    /// <param name="result">The result.</param>
    void OnResult(ResultRequest request, TResult result);
}
