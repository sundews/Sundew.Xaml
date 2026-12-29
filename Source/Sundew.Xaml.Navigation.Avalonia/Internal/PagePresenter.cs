// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PagePresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using Avalonia.Controls;
using Avalonia.Input;

/// <summary>
/// Holds a view while it is shown. Transitions move and fade this, so what an app sets on its view stays as it is.
/// </summary>
internal sealed class PagePresenter : Decorator
{
    static PagePresenter()
    {
        // Takes the keyboard until something on the page has it.
        FocusableProperty.OverrideDefaultValue<PagePresenter>(true);
        KeyboardNavigation.IsTabStopProperty.OverrideDefaultValue<PagePresenter>(false);
    }
}
