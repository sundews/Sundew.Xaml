// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageStackPanel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

/// <summary>
/// Lays out pages in a vertical stack. Only pages that the owning <see cref="PageStack"/> asks for have live controls;
/// every other page is represented by its last measured height, or by an estimate if it was never realized.
/// </summary>
internal sealed partial class PageStackPanel : Panel
{
    /// <summary>
    /// The height assumed for a page that was never measured, until some page has been.
    /// </summary>
    private const double DefaultEstimate = 600;

    private readonly PageStack owner;
    private IReadOnlyList<object?> items = Array.Empty<object?>();
    private Control?[] containers = Array.Empty<Control?>();
    private double[] measured = Array.Empty<double>();
    private double[] tops = Array.Empty<double>();
    private double[] heights = Array.Empty<double>();
    private double pageWidth;

    public PageStackPanel(PageStack owner)
    {
        this.owner = owner;

        // Empty space between and around the pages has to be hit, or the wheel over it would be routed past the
        // panel, where the stack listens, straight to the stack's own scroll viewer, which would scroll natively.
        this.Background = new SolidColorBrush(Colors.Transparent);
    }

    public int Count => this.items.Count;

    public IReadOnlyList<double> Tops => this.tops;

    public IReadOnlyList<double> Heights => this.heights;

    public double ExtentHeight { get; private set; }

    public bool IsRealized(int index) => index >= 0 && index < this.containers.Length && this.containers[index] is not null;

    public Control? ContainerAt(int index) => this.IsRealized(index) ? this.containers[index] : null;

    public IEnumerable<int> RealizedIndices()
    {
        for (var i = 0; i < this.containers.Length; i++)
        {
            if (this.containers[i] is not null)
            {
                yield return i;
            }
        }
    }

    /// <summary>
    /// Gets the index of the realized page whose container is, or contains, <paramref name="element"/>.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The page index, or -1 if none.</returns>
    public int IndexOfContainerContaining(DependencyObject element)
    {
        var current = element;
        while (VisualTreeHelper.GetParent(current) is { } parent)
        {
            if (ReferenceEquals(parent, this))
            {
                return current is Control control ? Array.IndexOf(this.containers, control) : -1;
            }

            current = parent;
        }

        return -1;
    }

    /// <summary>
    /// Replaces the pages. Pages that are still there keep their remembered height and their live control, so that
    /// focus and unsaved state survive inserts, removals and moves elsewhere in the stack.
    /// </summary>
    /// <param name="newItems">The pages.</param>
    /// <param name="map">Each old page's new index, -1 if it is gone.</param>
    public void SetItems(IReadOnlyList<object?> newItems, int[] map)
    {
        var newContainers = new Control?[newItems.Count];
        var newMeasured = new double[newItems.Count];
        for (var i = 0; i < newMeasured.Length; i++)
        {
            newMeasured[i] = double.NaN;
        }

        for (var i = 0; i < this.containers.Length; i++)
        {
            var j = i < map.Length ? map[i] : -1;
            if (j < 0)
            {
                this.Unrealize(i);
                continue;
            }

            newMeasured[j] = this.measured[i];
            if (this.containers[i] is { } container)
            {
                newContainers[j] = container;
                if (!ReferenceEquals(this.items[i], newItems[j]) && container is ContentControl contentControl)
                {
                    // An equal but different object: show the new one.
                    contentControl.Content = newItems[j];
                }
            }
        }

        this.items = newItems;
        this.containers = newContainers;
        this.measured = newMeasured;
        this.SortChildren();
        this.RecomputeLayout(this.owner.TrailingViewportHeight);
        this.InvalidateMeasure();
    }

    public void ApplyRealization(bool[] plan)
    {
        // A handler of PageRealized or PageUnrealized may change the items, which replaces the containers: the plan is
        // then for pages that moved, so stop, and leave it to the realization that the change brings.
        var containers = this.containers;
        for (var i = 0; i < containers.Length && ReferenceEquals(containers, this.containers); i++)
        {
            var wanted = i < plan.Length && plan[i];
            if (wanted && this.containers[i] is null)
            {
                this.Realize(i);
            }
            else if (!wanted && this.containers[i] is not null)
            {
                this.Unrealize(i);
            }
        }
    }

    public void UnrealizeAll()
    {
        for (var i = 0; i < this.containers.Length; i++)
        {
            this.Unrealize(i);
        }
    }

    /// <summary>
    /// Recomputes tops and heights from measured and estimated heights.
    /// </summary>
    /// <param name="viewportHeight">The space to leave below the last page's top, so that it can snap to the top.</param>
    public void RecomputeLayout(double viewportHeight)
    {
        var count = this.items.Count;
        if (this.tops.Length != count)
        {
            this.tops = new double[count];
            this.heights = new double[count];
        }

        var estimate = this.Estimate();
        var fill = this.FillHeight(viewportHeight);
        var padding = this.owner.Padding;
        var spacing = this.owner.Spacing;
        var y = padding.Top;
        for (var i = 0; i < count; i++)
        {
            this.tops[i] = y;
            if (!double.IsNaN(fill))
            {
                this.heights[i] = fill;
            }
            else
            {
                this.heights[i] = double.IsNaN(this.measured[i]) ? estimate : this.measured[i];
            }

            y += this.heights[i] + (i < count - 1 ? spacing : 0);
        }

        var contentHeight = y + padding.Bottom;

        // Leave room below the last page so that it, too, can snap to the top of the viewport.
        var lastSnap = count > 0 ? this.tops[count - 1] - padding.Top : 0;
        this.ExtentHeight = Math.Max(contentHeight, lastSnap + viewportHeight);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? this.owner.MaxPageWidth : availableSize.Width;
        var padding = this.owner.Padding;
        this.pageWidth = Math.Max(0, Math.Min(width - padding.Left - padding.Right, this.owner.MaxPageWidth));
        var fill = this.FillHeight(this.owner.TrailingViewportHeight);

        for (var i = 0; i < this.containers.Length; i++)
        {
            if (this.containers[i] is not { } container)
            {
                continue;
            }

            if (double.IsNaN(fill))
            {
                container.Measure(new Size(this.pageWidth, double.PositiveInfinity));
                this.measured[i] = container.DesiredSize.Height;
            }
            else
            {
                container.Measure(new Size(this.pageWidth, fill));
            }
        }

        this.RecomputeLayout(this.owner.TrailingViewportHeight);
        return new Size(Math.Max(0, double.IsInfinity(width) ? this.pageWidth + padding.Left + padding.Right : width), this.ExtentHeight);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var padding = this.owner.Padding;
        var available = Math.Max(0, finalSize.Width - padding.Left - padding.Right);
        var left = padding.Left + Math.Max(0, (available - this.pageWidth) / 2);

        for (var i = 0; i < this.containers.Length; i++)
        {
            if (this.containers[i] is { } container)
            {
                container.Arrange(new Rect(left, this.tops[i], this.pageWidth, this.heights[i]));
            }
        }

        this.owner.OnPanelArranged();
        return finalSize;
    }

    /// <summary>
    /// Gets a value indicating whether the focused element is <paramref name="container"/> or inside it.
    /// </summary>
    private static bool IsFocusWithin(UIElement container)
    {
        if (container.XamlRoot is not { } root || FocusManager.GetFocusedElement(root) is not DependencyObject focused)
        {
            return false;
        }

        for (DependencyObject? current = focused; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, container))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the height of every page when they fill the viewport, or NaN when pages are as tall as their content.
    /// </summary>
    private double FillHeight(double viewportHeight)
    {
        if (!this.owner.FillViewport || viewportHeight <= 0)
        {
            return double.NaN;
        }

        var padding = this.owner.Padding;
        return Math.Max(0, viewportHeight - padding.Top - padding.Bottom);
    }

    private double Estimate()
    {
        double sum = 0;
        var known = 0;
        foreach (var height in this.measured)
        {
            if (!double.IsNaN(height))
            {
                sum += height;
                known++;
            }
        }

        return known > 0 ? sum / known : DefaultEstimate;
    }

    private void Realize(int index)
    {
        var item = this.items[index];

        // Not a tab stop itself: Tab goes from the stack straight into the page's own controls.
        var container = new ContentControl
        {
            Content = item,
            ContentTemplate = this.owner.ItemTemplate,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = this.owner.FillViewport ? VerticalAlignment.Stretch : VerticalAlignment.Top,
            IsTabStop = false,
        };

        // Keep children in page order: Tab moves through them in this order.
        var position = 0;
        for (var i = 0; i < index; i++)
        {
            if (this.containers[i] is not null)
            {
                position++;
            }
        }

        this.containers[index] = container;
        this.Children.Insert(position, container);
        this.owner.OnPageRealized(index, item, container);
    }

    /// <summary>
    /// Puts the children back in page order after pages moved, keeping keyboard focus where it was.
    /// </summary>
    private void SortChildren()
    {
        var ordered = this.containers.Where(c => c is not null).Cast<Control>().ToList();
        if (ordered.SequenceEqual(this.Children.OfType<Control>()))
        {
            return;
        }

        var root = this.XamlRoot;
        var focused = root is null ? null : FocusManager.GetFocusedElement(root);
        for (var i = 0; i < ordered.Count; i++)
        {
            var current = this.Children.IndexOf(ordered[i]);
            if (current != i)
            {
                this.Children.Move((uint)current, (uint)i);
            }
        }

        // Moving an element in the tree may take focus from it, as removing it would.
        if (root is not null && focused is Control element && !ReferenceEquals(FocusManager.GetFocusedElement(root), element) && element.XamlRoot is not null)
        {
            element.Focus(FocusState.Programmatic);
        }
    }

    private void Unrealize(int index)
    {
        if (this.containers[index] is not { } container)
        {
            return;
        }

        if (IsFocusWithin(container))
        {
            // Removing the focused control would move focus elsewhere, and key presses would no longer reach the
            // stack: hand focus to the stack instead.
            this.owner.Focus(FocusState.Programmatic);
        }

        this.containers[index] = null;
        this.Children.Remove(container);
        if (container is ContentControl contentControl)
        {
            contentControl.Content = null;
        }

        this.owner.OnPageUnrealized(index, index < this.items.Count ? this.items[index] : null, container);
    }
}
