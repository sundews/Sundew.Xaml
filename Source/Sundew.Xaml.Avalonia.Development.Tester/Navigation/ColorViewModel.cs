// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ColorViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester.Navigation;

using System.Collections.Generic;
using Sundew.Navigation;

/// <summary>
/// A page that gives a result to the one that opened it.
/// </summary>
[Route("color")]
public sealed partial class ColorViewModel : ViewModel, IRoutable<ColorParameters, PickedColor>
{
    public ColorViewModel(ColorParameters parameters, INavigationScope scope)
    {
        this.Current = parameters.Current;
        this.PickCommand = new AsyncCommand(async color => await scope.CompleteAsync(new PickedColor((string)color!)));
    }

    public string Current { get; }

    public IReadOnlyList<string> Colors { get; } = ["Crimson", "SeaGreen", "RoyalBlue", "Goldenrod", "Gray"];

    public AsyncCommand PickCommand { get; }
}
