// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HandWrittenOrderViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

using System;
using Sundew.Base.Identification;

/// <summary>
/// The same as <see cref="OrderViewModel"/>, written by hand.
/// </summary>
public sealed class HandWrittenOrderViewModel(HandWrittenOrderParameters parameters) : IRoutable<HandWrittenOrderParameters>, IStateContributor
{
    public HandWrittenOrderParameters Parameters { get; } = parameters;

    public int SelectedTab { get; set; }

    public HandWrittenOrderLinesViewModel Lines { get; } = new();

    public void CaptureState(ValueIdBuilder state) => state.Add(this.SelectedTab).AddState(this.Lines);

    public void RestoreState(ValueId state, IFormatProvider formatProvider)
    {
        this.SelectedTab = state.GetScalar(this.SelectedTab, formatProvider);
        state.RestoreChild(this.Lines, formatProvider);
    }
}
