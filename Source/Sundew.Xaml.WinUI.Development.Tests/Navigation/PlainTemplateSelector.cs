// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PlainTemplateSelector.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.WinUI.Development.Tests.Navigation;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Sundew.Xaml.Development.Tests.Navigation;

public sealed partial class PlainTemplateSelector : DataTemplateSelector
{
    private readonly DataTemplate template = (DataTemplate)XamlReader.Load("""
        <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
          <TextBlock x:Name="Plain" Text="Templated"/>
        </DataTemplate>
        """);

    protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container)
    {
        return item is PlainViewModel ? this.template : null;
    }

    protected override DataTemplate? SelectTemplateCore(object item) => this.SelectTemplateCore(item, null!);
}
