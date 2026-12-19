// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SelectionMenuPlacement.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Interactions.Internal;

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.VisualTree;

/// <summary>
/// Places the menu a text box shows after its selection handles are let go, so that it covers neither the selected text
/// nor the handles, which the user still needs to see to check and adjust what is selected.
/// </summary>
/// <remarks>
/// The platform hangs that menu from a point one line above the handles and lets it grow downwards, over both. It also
/// opens the menu while it is showing the handles, before they are laid out, so where they will be is worked out from the
/// selection: they hang from its bottom edge.
/// </remarks>
internal static class SelectionMenuPlacement
{
    private const double Gap = 8;

    // The resource the theme sizes the handles with.
    private const string HandleSizeKey = "TextSelectHandleSize";

    /// <summary>
    /// Replaces the placement of a text box's menu for the request being raised, when the request is the one its
    /// selection handles raise: with no pointer position, with a selection, and with a placement of its own already set.
    /// </summary>
    /// <param name="e">The request, tunneling.</param>
    public static void Apply(ContextRequestedEventArgs e)
    {
        if (e.Source is not TextBox textBox
            || textBox.SelectionStart == textBox.SelectionEnd
            || textBox.ContextFlyout is not PopupFlyoutBase { Placement: PlacementMode.Custom } flyout
            || e.TryGetPosition(null, out _))
        {
            return;
        }

        // The platform puts its own placement back once the request has been raised; the menu is placed while it is.
        flyout.CustomPopupPlacementCallback = placement => Place(textBox, placement);
    }

    private static void Place(TextBox textBox, CustomPopupPlacement placement)
    {
        if (TopLevel.GetTopLevel(textBox) is not { } topLevel || KeepClear(textBox, topLevel) is not { } keepClear)
        {
            return;
        }

        // Above what is selected, or below it where there is no room above: the positioner flips it.
        placement.AnchorRectangle = keepClear.Inflate(new Thickness(0, Gap));
        placement.Anchor = PopupAnchor.Top;
        placement.Gravity = PopupGravity.Top;
        placement.Offset = default;
        placement.ConstraintAdjustment = PopupPositionerConstraintAdjustment.FlipY | PopupPositionerConstraintAdjustment.SlideX;
    }

    private static Rect? KeepClear(TextBox textBox, TopLevel topLevel)
    {
        if (textBox.GetVisualDescendants().OfType<TextPresenter>().FirstOrDefault() is not { } presenter
            || textBox.TransformToVisual(topLevel) is not { } boxToTop
            || presenter.TransformToVisual(topLevel) is not { } presenterToTop)
        {
            return null;
        }

        var start = Math.Min(textBox.SelectionStart, textBox.SelectionEnd);
        var length = Math.Abs(textBox.SelectionEnd - textBox.SelectionStart);
        var visible = new Rect(textBox.Bounds.Size).TransformToAABB(boxToTop);
        Rect? keepClear = null;
        foreach (var run in presenter.TextLayout.HitTestTextRange(start, length))
        {
            var bounds = run.TransformToAABB(presenterToTop).Intersect(visible);
            if (bounds.Width > 0 || bounds.Height > 0)
            {
                keepClear = keepClear?.Union(bounds) ?? bounds;
            }
        }

        if (keepClear is not { } text)
        {
            return null;
        }

        // The handles hang below the text in a layer of their own, above everything else in the top level.
        var withHandles = text;
        var handleHeight = 0d;
        foreach (var handle in topLevel.GetVisualDescendants().OfType<TextSelectionHandle>())
        {
            if (handle.IsEffectivelyVisible && handle.Bounds.Height > 0 && handle.TransformToVisual(topLevel) is { } handleToTop)
            {
                handleHeight = Math.Max(handleHeight, handle.Bounds.Height);
                withHandles = withHandles.Union(new Rect(handle.Bounds.Size).TransformToAABB(handleToTop));
            }
        }

        if (handleHeight == 0 && textBox.TryFindResource(HandleSizeKey, out var size) && size is double themed)
        {
            handleHeight = themed;
        }

        return withHandles.Union(new Rect(text.X, text.Bottom, text.Width, handleHeight));
    }
}
