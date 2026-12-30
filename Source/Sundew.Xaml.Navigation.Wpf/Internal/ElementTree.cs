// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ElementTree.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

/// <summary>
/// What a host asks about the elements around it.
/// </summary>
internal static class ElementTree
{
    /// <summary>
    /// Gets the elements above one, the nearest first. It ends at the root of the window or of the popup.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The elements above it.</returns>
    public static IEnumerable<DependencyObject> GetAncestors(DependencyObject element)
    {
        for (var parent = GetParent(element); parent != null; parent = GetParent(parent))
        {
            yield return parent;
        }
    }

    /// <summary>
    /// Gets whether an element, or something in it, has the keyboard, or gets it when its window is active again.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns><c>true</c>, if it has.</returns>
    public static bool HasFocus(UIElement element)
    {
        return element.IsKeyboardFocusWithin
               || (FocusManager.GetFocusedElement(FocusManager.GetFocusScope(element)) is DependencyObject focused
                   && (focused == element || GetAncestors(focused).Contains(element)));
    }

    /// <summary>
    /// Moves the focus. In a window that is not active the element gets the keyboard when the window is activated, since taking it now would activate the window.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="hasKeyboard">Whether the window has the keyboard.</param>
    public static void Focus(IInputElement element, bool hasKeyboard)
    {
        if (hasKeyboard)
        {
            Keyboard.Focus(element);
        }
        else if (element is DependencyObject dependencyObject)
        {
            FocusManager.SetFocusedElement(FocusManager.GetFocusScope(dependencyObject), element);
        }
    }

    private static DependencyObject? GetParent(DependencyObject element)
    {
        // The parts of a text, such as a hyperlink, are not visuals.
        return element is Visual or Visual3D ? VisualTreeHelper.GetParent(element) : LogicalTreeHelper.GetParent(element);
    }
}
