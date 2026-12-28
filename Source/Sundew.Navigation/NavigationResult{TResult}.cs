// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationResult{TResult}.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using Sundew.DiscriminatedUnions;

/// <summary>
/// The outcome of opening a page or a dialog for a result.
/// </summary>
/// <typeparam name="TResult">The type of the result.</typeparam>
[DiscriminatedUnion]
public abstract partial record NavigationResult<TResult>
{
    /// <summary>
    /// The page gave a result.
    /// </summary>
    /// <param name="Result">The result.</param>
    public sealed partial record Completed(TResult Result) : NavigationResult<TResult>;

    /// <summary>
    /// The page was left without a result.
    /// </summary>
    public sealed partial record Cancelled : NavigationResult<TResult>;

    /// <summary>
    /// The page was never shown.
    /// </summary>
    /// <param name="Reason">The reason.</param>
    public sealed partial record NotShown(NavigationResult Reason) : NavigationResult<TResult>;
}
