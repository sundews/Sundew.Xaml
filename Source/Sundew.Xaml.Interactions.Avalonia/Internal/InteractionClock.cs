// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InteractionClock.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions.Internal;

using System;
using System.Diagnostics;

/// <summary>
/// The time the recognizers measure contacts by. Monotonic, unlike the wall clock.
/// </summary>
internal static class InteractionClock
{
    private static readonly Stopwatch Stopwatch = Stopwatch.StartNew();

    /// <summary>
    /// Gets the time now.
    /// </summary>
    public static TimeSpan Now => Stopwatch.Elapsed;
}
