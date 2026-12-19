// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FileItem.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester;

/// <summary>
/// A file in the list.
/// </summary>
/// <param name="Name">The file name.</param>
/// <param name="Kind">What kind of file it is, as shown in its tooltip.</param>
/// <param name="Glyph">The letter the kind is shown with.</param>
/// <param name="Modified">When it was last changed.</param>
/// <param name="Size">How big it is.</param>
public sealed record FileItem(string Name, string Kind, string Glyph, string Modified, string Size)
{
    public string Details => $"{this.Modified} · {this.Size}";

    public string KindToolTip => $"{this.Kind}, {this.Size}";
}
