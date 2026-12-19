// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LogEntry.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester;

/// <summary>
/// A line in the interaction log.
/// </summary>
/// <param name="Input">The input the user asked with, such as "Touch · swipe".</param>
/// <param name="Text">What was asked for, and of what.</param>
/// <param name="Timing">How long it took, if known.</param>
public sealed record LogEntry(string Input, string Text, string Timing);
