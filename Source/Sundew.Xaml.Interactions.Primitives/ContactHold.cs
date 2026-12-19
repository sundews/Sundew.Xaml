// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ContactHold.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

/// <summary>
/// What a contact held still on an element asks for.
/// </summary>
public enum ContactHold
{
    /// <summary>
    /// Nothing: the element has neither a tooltip nor an action of its own for a hold.
    /// </summary>
    None,

    /// <summary>
    /// The element's tooltip, as hovering asks for it.
    /// </summary>
    Help,

    /// <summary>
    /// The element's own action for a hold, such as starting to select in a list, which it has given the hold to
    /// instead of its tooltip.
    /// </summary>
    Action,
}
