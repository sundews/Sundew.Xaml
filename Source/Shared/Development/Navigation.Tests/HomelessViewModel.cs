// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HomelessViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Development.Tests.Navigation;

using System;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;

/// <summary>
/// Cannot be created, since nobody provides what it needs.
/// </summary>
/// <param name="missing">The missing service.</param>
[Route("homeless", View = typeof(ConfirmDetailsView))]
public sealed class HomelessViewModel(ICloneable missing) : IRoutable
{
    public ICloneable Missing { get; } = missing;
}
