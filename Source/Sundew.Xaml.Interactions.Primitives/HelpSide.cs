// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HelpSide.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

/// <summary>
/// Where help for a finger is shown, as seen from the finger.
/// </summary>
public enum HelpSide
{
    /// <summary>
    /// Above the finger, where neither the finger nor the hand covers it.
    /// </summary>
    Above,

    /// <summary>
    /// Left of the finger, when there is no room above it.
    /// </summary>
    Left,

    /// <summary>
    /// Right of the finger, when there is no room above it or left of it.
    /// </summary>
    Right,
}
