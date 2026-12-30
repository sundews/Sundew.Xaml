// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PlainTemplateSelector.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Maui.Development.Tests.Navigation;

using Microsoft.Maui.Controls;
using Sundew.Xaml.Development.Tests.Navigation;

public sealed partial class PlainTemplateSelector : DataTemplateSelector
{
    private readonly DataTemplate template = new(() => new Label { StyleId = "Plain", Text = "Templated" });

    protected override DataTemplate? OnSelectTemplate(object item, BindableObject container)
    {
        return item is PlainViewModel ? this.template : null;
    }
}
