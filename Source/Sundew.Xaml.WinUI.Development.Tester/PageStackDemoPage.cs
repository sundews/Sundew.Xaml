// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageStackDemoPage.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.WinUI.Development.Tester;

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml;

/// <summary>
/// A page of the page stack demo.
/// </summary>
/// <param name="Title">The title.</param>
/// <param name="Body">The text.</param>
/// <param name="MinHeight">How tall the page is at least.</param>
/// <param name="ListItems">The items of a list on the page, if it has one.</param>
public sealed record PageStackDemoPage(string Title, string Body, double MinHeight, IReadOnlyList<string>? ListItems)
{
    private const string Lorem = "Lorem ipsum dolor sit amet, consetetur sadipscing elitr, sed diam nonumy eirmod tempor invidunt ut labore et dolore magna aliquyam erat, sed diam voluptua.";

    /// <summary>
    /// Gets whether the list is shown, said as a visibility, which a compiled binding takes as it is.
    /// </summary>
    public Visibility ListVisibility => this.ListItems is null ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>
    /// Makes the twelve pages of the demo.
    /// </summary>
    /// <returns>The pages.</returns>
    public static PageStackDemoPage[] CreatePages()
    {
        var items = Enumerable.Range(1, 60).Select(i => string.Format(CultureInfo.InvariantCulture, "List item {0}", i)).ToList();
        return
        [
            new("1. Welcome", "Scroll with the wheel, a touchpad, Page Up and Down or the arrow keys: the stack always comes to rest on a page.", 300, null),
            new("2. Medium", Lorem, 520, null),
            new("3. Taller than the window", "This page is taller than the window, so the wheel scrolls through it before moving on. " + Lorem, 1800, null),
            new("4. Short", Lorem, 260, null),
            new("5. A list", "The list gets the wheel first. With nested scroll chaining off, the wheel stops at its ends and its scrollbar shows why.", 420, items),
            new("6. Medium", Lorem, 640, null),
            new("7. Short", Lorem, 380, null),
            new("8. Tall", Lorem, 900, null),
            new("9. Short", Lorem, 300, null),
            new("10. Medium", Lorem, 700, null),
            new("11. Medium", Lorem, 450, null),
            new("12. The end", "The last page snaps to the top as well, with space left below it.", 560, null),
        ];
    }
}
