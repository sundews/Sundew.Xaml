// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HandWrittenOrderLinesViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

using System;
using Sundew.Base.Identification;

public sealed class HandWrittenOrderLinesViewModel : IStateContributor
{
    public int SelectedLineId { get; set; }

    public double ScrollOffset { get; set; }

    public void CaptureState(ValueIdBuilder state) => state.Add(this.SelectedLineId).Add(this.ScrollOffset);

    public void RestoreState(ValueId state, IFormatProvider formatProvider)
    {
        this.SelectedLineId = state.GetScalar(this.SelectedLineId, formatProvider);
        this.ScrollOffset = state.GetScalar(this.ScrollOffset, formatProvider);
    }
}
