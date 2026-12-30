// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OrderLinesViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Development.Navigation;

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Sundew.Navigation;

/// <summary>
/// Part of a page, with state that is saved as a branch of the page's.
/// </summary>
public sealed partial class OrderLinesViewModel : ViewModel, IStateContributor
{
    // Uno reads the path of a one way or two way x:Bind by reflection as well. Trimming keeps the properties of the view
    // model that a view has, but not those of one inside it, and then the binding silently shows nothing.
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(OrderLinesViewModel))]
    public OrderLinesViewModel()
    {
    }

    public IReadOnlyList<string> Lines { get; } = new[] { "Coffee", "Tea", "Sugar", "Milk" };

    [Persist]
    public int SelectedIndex
    {
        get;
        set => this.Set(ref field, value);
    } = -1;
}
