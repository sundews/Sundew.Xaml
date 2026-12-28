// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationResult.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;
using Sundew.Base.Identification;
using Sundew.DiscriminatedUnions;

/// <summary>
/// The outcome of a request to navigate.
/// </summary>
[DiscriminatedUnion]
public abstract partial record NavigationResult
{
    /// <summary>
    /// The page is shown.
    /// </summary>
    /// <param name="Entry">The entry.</param>
    public sealed partial record Navigated(NavigationEntry Entry) : NavigationResult;

    /// <summary>
    /// A page did not want to be left.
    /// </summary>
    /// <param name="By">The entry of the page that refused, which can be a page of a nested navigator or a dialog.</param>
    public sealed partial record Refused(NavigationEntry By) : NavigationResult;

    /// <summary>
    /// A newer request took over, or the page that owns the navigator was left in the meantime.
    /// </summary>
    public sealed partial record Superseded : NavigationResult;

    /// <summary>
    /// There is no route with the name.
    /// </summary>
    /// <param name="Id">The id without a route.</param>
    public sealed partial record UnknownRoute(Id Id) : NavigationResult;

    /// <summary>
    /// The parameters cannot be read, for example because a link has text where a number should be.
    /// </summary>
    /// <param name="Id">The id.</param>
    /// <param name="Error">The error.</param>
    public sealed partial record InvalidParameters(Id Id, Exception Error) : NavigationResult;

    /// <summary>
    /// The stack has fewer entries than were asked for.
    /// </summary>
    public sealed partial record NothingToGoTo : NavigationResult;
}
