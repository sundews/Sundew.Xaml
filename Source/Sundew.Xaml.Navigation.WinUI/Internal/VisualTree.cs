// --------------------------------------------------------------------------------------------------------------------
// <copyright file="VisualTree.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System.Collections.Generic;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;
using Windows.UI.Core;

/// <summary>
/// What a host asks about the elements around it.
/// </summary>
internal static class VisualTree
{
    /// <summary>
    /// Gets the elements above one, the nearest first. It ends at the root of the window or of the popup.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The elements above it.</returns>
    public static IEnumerable<UIElement> GetAncestors(UIElement element)
    {
        for (var parent = VisualTreeHelper.GetParent(element); parent != null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is UIElement parentElement)
            {
                yield return parentElement;
            }
        }
    }

    public static bool HasFocus(UIElement element)
    {
        if (element.XamlRoot == null || FocusManager.GetFocusedElement(element.XamlRoot) is not UIElement focused)
        {
            return false;
        }

        if (focused == element)
        {
            return true;
        }

        foreach (var ancestor in GetAncestors(focused))
        {
            if (ancestor == element)
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsVisible(UIElement element)
    {
        if (element.Visibility == Visibility.Collapsed)
        {
            return false;
        }

        foreach (var ancestor in GetAncestors(element))
        {
            if (ancestor.Visibility == Visibility.Collapsed)
            {
                return false;
            }
        }

        return true;
    }

    public static bool IsPressed(VirtualKey key)
    {
        return InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
    }
}
