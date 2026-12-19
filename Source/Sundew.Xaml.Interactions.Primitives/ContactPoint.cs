// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ContactPoint.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions;

/// <summary>
/// Where a contact is, in device independent pixels of whatever element the platform measures it against.
/// </summary>
/// <param name="X">The horizontal position.</param>
/// <param name="Y">The vertical position.</param>
public readonly record struct ContactPoint(double X, double Y);
