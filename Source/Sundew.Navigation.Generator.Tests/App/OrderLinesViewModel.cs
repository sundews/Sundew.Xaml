// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OrderLinesViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

public sealed partial class OrderLinesViewModel : IStateContributor
{
    [Persist]
    public int SelectedLineId { get; set; }

    [Persist]
    public double ScrollOffset { get; set; }
}
