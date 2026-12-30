// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PagePresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System.Windows.Controls;
using System.Windows.Input;

/// <summary>
/// Holds a view while it is shown. Transitions move and fade this, so what an app sets on its view stays as it is.
/// </summary>
internal sealed class PagePresenter : Decorator
{
    public PagePresenter()
    {
        // Takes the keyboard until something on the page has it. It cannot be reached with Tab.
        this.Focusable = true;
        this.FocusVisualStyle = null;
        KeyboardNavigation.SetIsTabStop(this, false);
    }
}
