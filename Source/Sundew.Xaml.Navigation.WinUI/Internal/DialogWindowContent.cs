// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogWindowContent.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

/// <summary>
/// Tells how large its child wants to be, whatever the size of the window is.
/// </summary>
internal sealed partial class DialogWindowContent : Grid
{
    private Size wantedSize;

    public event Action<Size>? WantedSizeChanged;

    public Size MaximumSize { get; set; }

    protected override Size MeasureOverride(Size availableSize)
    {
        // The child is measured with the most a window can give it, and again with what it has.
        var size = base.MeasureOverride(this.MaximumSize);
        if (size != this.wantedSize)
        {
            this.wantedSize = size;
            this.WantedSizeChanged?.Invoke(size);
        }

        return availableSize.Width >= size.Width && availableSize.Height >= size.Height ? size : base.MeasureOverride(availableSize);
    }
}
