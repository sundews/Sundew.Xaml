// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OrdersViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests.App;

using System;
using Sundew.Base.Identification;

public sealed class OrdersViewModel(INavigationScope scope) : PageViewModel(scope), IRoutable, IStateContributor
{
    public string Filter { get; set; } = string.Empty;

    public void CaptureState(ValueIdBuilder state) => state.Add(this.Filter);

    public void RestoreState(ValueId state, IFormatProvider formatProvider) => this.Filter = state.GetScalar(this.Filter, formatProvider);
}
