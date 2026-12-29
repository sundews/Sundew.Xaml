// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ViewRegistration.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Model;

/// <summary>
/// The view of a view model.
/// </summary>
/// <param name="ViewModelType">The type of the view model.</param>
/// <param name="Creation">The expression that creates the view.</param>
internal sealed record ViewRegistration(string ViewModelType, string Creation);
