// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestPage.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tests;

/// <summary>
/// A page of a page stack under test, whose view has a fixed height. With <paramref name="Inner"/>, the page is a
/// scroll viewer around content that tall instead.
/// </summary>
/// <param name="Index">The number of the page, to tell pages apart after they moved.</param>
/// <param name="Height">The height of the page's view.</param>
/// <param name="Inner">The height of the content of a scroll viewer filling the page, if it is one.</param>
public sealed record TestPage(int Index, double Height, double? Inner = null);
