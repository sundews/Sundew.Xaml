// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HelpPlacement.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

/// <summary>
/// Decides where the help a finger asked for goes. Never below the finger: the finger and the hand that holds it cover
/// what is below it, so help shown there is help the user cannot read.
/// </summary>
public static class HelpPlacement
{
    /// <summary>
    /// Chooses the side of the finger to show help on. Above when the help fits there. Otherwise beside the finger,
    /// left first, since most people use their right hand, whose finger comes in from below right and covers more of
    /// the right side. When the help fits on neither side, the side with more room, where it is cut off the least.
    /// </summary>
    /// <param name="finger">Where the finger touches, in the coordinates of the area the help is shown in.</param>
    /// <param name="helpWidth">The width of the help.</param>
    /// <param name="helpHeight">The height of the help.</param>
    /// <param name="areaWidth">The width of the area the help is shown in, which starts at 0.</param>
    /// <param name="clearance">How far from the point the finger touches the help keeps.</param>
    /// <returns>The side.</returns>
    public static HelpSide Choose(ContactPoint finger, double helpWidth, double helpHeight, double areaWidth, double clearance)
    {
        if (finger.Y - clearance >= helpHeight)
        {
            return HelpSide.Above;
        }

        var roomLeft = finger.X - clearance;
        var roomRight = areaWidth - finger.X - clearance;
        if (roomLeft >= helpWidth)
        {
            return HelpSide.Left;
        }

        if (roomRight >= helpWidth)
        {
            return HelpSide.Right;
        }

        return roomLeft >= roomRight ? HelpSide.Left : HelpSide.Right;
    }
}
