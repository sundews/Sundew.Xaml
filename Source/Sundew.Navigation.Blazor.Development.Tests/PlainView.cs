// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PlainView.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Development.Tests;

using Microsoft.AspNetCore.Components.Rendering;

/// <summary>
/// A view that does not call its base class, as it is easy to forget.
/// </summary>
public sealed class PlainView : NavigationView<PlainViewModel>
{
    protected override void OnParametersSet()
    {
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, "View of " + this.ViewModel.Text);
    }
}
