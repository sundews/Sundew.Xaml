// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ViewsByConventionAttribute.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;

/// <summary>
/// Lets <c>AddGeneratedViews</c> find the views in this assembly by name: <c>OrderView</c> is the view of <c>OrderViewModel</c>. In Blazor it can be <c>OrderView.razor</c>.
/// This also finds views for view models in referenced assemblies. A route with <see cref="RouteAttribute.View"/> keeps that one.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class ViewsByConventionAttribute : Attribute
{
}
