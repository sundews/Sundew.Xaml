// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HostedPage.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.ComponentModel;
using Microsoft.Maui.Controls;

/// <summary>
/// The page around a view that is not a page itself. Without a view it stands for an entry of the history that has no page at the moment.
/// </summary>
internal sealed class HostedPage : ContentPage
{
    /// <summary>
    /// What a view can say about the page around it.
    /// </summary>
    private static readonly BindableProperty[] PageProperties =
    [
        TitleProperty,
        NavigationPage.HasNavigationBarProperty,
        NavigationPage.HasBackButtonProperty,
        NavigationPage.BackButtonTitleProperty,
        NavigationPage.IconColorProperty,
        NavigationPage.TitleIconImageSourceProperty,
        NavigationPage.TitleViewProperty,
    ];

    private View? view;

    /// <summary>
    /// Gets or sets the view. Set this instead of <see cref="ContentPage.Content"/>.
    /// </summary>
    public View? View
    {
        get
        {
            return this.view;
        }

        set
        {
            if (this.view == value)
            {
                return;
            }

            this.view?.PropertyChanged -= this.OnViewPropertyChanged;
            this.view?.BindingContextChanged -= this.OnViewBindingContextChanged;
            this.view = value;
            if (value?.Parent is HostedPage formerPage)
            {
                // A view cannot be in two places, not even for as long as the page before is on its way out.
                formerPage.View = null;
            }

            this.Content = value;
            if (value != null)
            {
                value.PropertyChanged += this.OnViewPropertyChanged;
                value.BindingContextChanged += this.OnViewBindingContextChanged;
                this.BindingContext = value.BindingContext;
                foreach (var property in PageProperties)
                {
                    this.Copy(property, value);
                }
            }
        }
    }

    /// <inheritdoc/>
    protected override bool OnBackButtonPressed()
    {
        // The back button in the bar of iOS only asks the page.
        return this.Parent is NavigationHostPage host && host.GoBack();
    }

    private void OnViewBindingContextChanged(object? sender, EventArgs e)
    {
        // A title view is inside the page, not inside the view.
        this.BindingContext = ((View)sender!).BindingContext;
    }

    private void OnViewPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        foreach (var property in PageProperties)
        {
            if (property.PropertyName == e.PropertyName)
            {
                this.Copy(property, (View)sender!);
            }
        }
    }

    private void Copy(BindableProperty property, View from)
    {
        if (from.IsSet(property))
        {
            this.SetValue(property, from.GetValue(property));
        }
        else
        {
            this.ClearValue(property);
        }
    }
}
