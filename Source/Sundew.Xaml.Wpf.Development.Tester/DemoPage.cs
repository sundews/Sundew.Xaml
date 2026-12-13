// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DemoPage.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tester;

using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

/// <summary>
/// A page of the page stack demo.
/// </summary>
/// <param name="Title">The title, also shown in the list of pages.</param>
/// <param name="Description">What to try on the page.</param>
/// <param name="ParagraphCount">How many paragraphs of text the page has.</param>
/// <param name="ListItemCount">How many items the page's own list has, none for no list.</param>
/// <param name="Tint">The background of the page.</param>
public sealed record DemoPage(string Title, string Description, int ParagraphCount, int ListItemCount, Color Tint)
{
    private const string Paragraph =
        "Lorem ipsum dolor sit amet, consetetur sadipscing elitr, sed diam nonumy eirmod tempor invidunt ut labore et "
        + "dolore magna aliquyam erat, sed diam voluptua. At vero eos et accusam et justo duo dolores et ea rebum.";

    /// <summary>
    /// Gets a value indicating whether the page has a list of its own.
    /// </summary>
    public bool HasList => this.ListItemCount > 0;

    /// <summary>
    /// Gets the items of the page's own list.
    /// </summary>
    public IReadOnlyList<string> ListItems => Enumerable.Range(1, this.ListItemCount).Select(i => $"Item {i}").ToList();

    /// <summary>
    /// Gets the paragraphs of text.
    /// </summary>
    public IReadOnlyList<string> Paragraphs => Enumerable.Repeat(Paragraph, this.ParagraphCount).ToList();

    /// <summary>
    /// Gets twelve pages of mixed heights: one taller than the window, and one with a list of 60 items.
    /// </summary>
    /// <returns>The pages.</returns>
    public static IReadOnlyList<DemoPage> All()
    {
        var tints = new[] { Color.FromRgb(232, 240, 254), Color.FromRgb(234, 246, 236), Color.FromRgb(253, 242, 226), Color.FromRgb(243, 236, 250) };
        return Enumerable.Range(1, 12).Select(i => i switch
        {
            4 => new DemoPage($"Page {i}: a list", "Scroll over the list, then on at its end.", 1, 60, tints[i % 4]),
            7 => new DemoPage($"Page {i}: taller than the window", "Scrolled through before the next page.", 18, 0, tints[i % 4]),
            _ => new DemoPage($"Page {i}", "One wheel notch, Page Down or a touchpad swipe moves one page.", 1 + (i % 3), 0, tints[i % 4]),
        }).ToList();
    }
}
