// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RouteName.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

using System.Linq;

/// <summary>
/// Checks the names of routes.
/// </summary>
internal static class RouteName
{
    /// <summary>
    /// Determines whether a name can be part of a link and of a saved session without being escaped.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns><c>true</c>, if it can.</returns>
    public static bool IsValid(string name)
    {
        return name.Split('/').All(segment => segment.Length > 0 && segment.All(x => char.IsLetterOrDigit(x) || x is '-' or '_' or '.'));
    }
}
