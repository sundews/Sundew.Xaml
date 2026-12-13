// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageMath.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System.Collections.Generic;

/// <summary>
/// Small helpers the page stack needs on every target framework, netstandard2.0 included, which has no Math.Clamp.
/// </summary>
internal static class PageMath
{
    public static double Clamp(double value, double min, double max)
    {
        if (max < min)
        {
            return min;
        }

        return value < min ? min : value > max ? max : value;
    }

    public static int Clamp(int value, int min, int max)
    {
        if (max < min)
        {
            return min;
        }

        return value < min ? min : value > max ? max : value;
    }

    public static double[] ToArray(IReadOnlyList<double> values)
    {
        var result = new double[values.Count];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = values[i];
        }

        return result;
    }

    public static bool IsUsableHeight(double height) => !double.IsNaN(height) && !double.IsInfinity(height) && height > 0;
}
