// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ColorPickerViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests.App;

public sealed class ColorPickerViewModel(PickedColor parameters, INavigationScope scope) : PageViewModel(scope), IRoutable<PickedColor, PickedColor>
{
    public PickedColor Parameters { get; } = parameters;
}
