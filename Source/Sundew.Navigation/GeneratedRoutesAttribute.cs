// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GeneratedRoutesAttribute.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;
using System.Collections.Generic;
using System.ComponentModel;

/// <summary>
/// Tells the generator which class registers the routes of an assembly. Only generated code uses this.
/// </summary>
/// <param name="registration">The class.</param>
/// <param name="withoutView">The view models that have no view yet.</param>
[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class GeneratedRoutesAttribute(Type registration, params Type[] withoutView) : Attribute
{
    /// <summary>
    /// Gets the class that registers the routes.
    /// </summary>
    public Type Registration { get; } = registration;

    /// <summary>
    /// Gets the view models that have no view yet.
    /// </summary>
    public IReadOnlyList<Type> WithoutView { get; } = withoutView;
}
