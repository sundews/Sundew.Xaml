// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OrderLinesViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester.Navigation;

using System.Collections.Generic;
using Sundew.Navigation;

/// <summary>
/// Part of a page, with state that is saved as a branch of the page's.
/// </summary>
public sealed partial class OrderLinesViewModel : ViewModel, IStateContributor
{
    public IReadOnlyList<string> Lines { get; } = ["Coffee", "Tea", "Sugar", "Milk"];

    [Persist]
    public int SelectedIndex
    {
        get;
        set => this.Set(ref field, value);
    } = -1;
}
