// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ContactMath.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

using System;

/// <summary>
/// Small helpers the recognizer needs on every target framework, netstandard2.0 included, which has neither Math.Clamp
/// nor Math.CopySign.
/// </summary>
internal static class ContactMath
{
    public static double Clamp(double value, double min, double max)
    {
        return value < min ? min : value > max ? max : value;
    }

    public static double CopySign(double magnitude, double sign)
    {
        var absolute = Math.Abs(magnitude);
        return sign < 0 ? -absolute : absolute;
    }
}
