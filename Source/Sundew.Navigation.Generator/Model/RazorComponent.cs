// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RazorComponent.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Model;

/// <summary>
/// A Blazor component that is written in a .razor file.
/// </summary>
/// <param name="Name">The name.</param>
/// <param name="FullName">The full name of its type.</param>
internal sealed record RazorComponent(string Name, string FullName);
