// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OrderViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests.App;

using System;
using System.Collections.Generic;
using Sundew.Base.Identification;

public sealed class OrderViewModel(OrderParameters parameters, INavigationScope scope)
    : PageViewModel(scope), IRoutable<OrderParameters>, IStateContributor, IResultReceiver<PickedColor>
{
    public OrderParameters Parameters { get; } = parameters;

    public int SelectedTab { get; set; }

    public OrderLinesViewModel Lines { get; } = new();

    public List<(ResultRequest Request, PickedColor Result)> Results { get; } = new();

    public void CaptureState(ValueIdBuilder state) => state.Add(this.SelectedTab).AddState(this.Lines);

    public void RestoreState(ValueId state, IFormatProvider formatProvider)
    {
        this.SelectedTab = state.GetScalar(this.SelectedTab, formatProvider);
        state.RestoreChild(this.Lines, formatProvider);
    }

    public void OnResult(ResultRequest request, PickedColor result) => this.Results.Add((request, result));
}
