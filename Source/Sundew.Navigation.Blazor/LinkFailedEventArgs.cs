// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LinkFailedEventArgs.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor;

using System;

/// <summary>
/// Event arguments for <see cref="BrowserHistory.LinkFailed"/>.
/// </summary>
/// <param name="uri">The address.</param>
/// <param name="result">The outcome of navigating, or <c>null</c> if the address is not a route at all.</param>
public sealed class LinkFailedEventArgs(string uri, NavigationResult? result) : EventArgs
{
    /// <summary>
    /// Gets the address.
    /// </summary>
    public string Uri { get; } = uri;

    /// <summary>
    /// Gets the outcome, which is <see cref="NavigationResult.UnknownRoute"/> or <see cref="NavigationResult.InvalidParameters"/>, or <c>null</c> if the address is not a route at all.
    /// </summary>
    public NavigationResult? Result { get; } = result;
}
