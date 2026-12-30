// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageViews.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using Microsoft.Maui.Controls;
using Sundew.Navigation;
using NavigationPage = Sundew.Navigation.NavigationPage;

/// <summary>
/// Creates the views of pages.
/// </summary>
internal static class PageViews
{
    /// <summary>
    /// The host that made a view. A view lives and dies with the window it was made in, so another host makes its own.
    /// </summary>
    private static readonly BindableProperty HostProperty = BindableProperty.CreateAttached("Host", typeof(VisualElement), typeof(PageViews), null);

    /// <summary>
    /// Gets the view of a page. It is created if there is none that belongs to the host.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="host">The host.</param>
    /// <param name="former">The view the host still has from an earlier page of the same entry, whose view model is gone. It is used instead of a new one.</param>
    /// <returns>The view.</returns>
    public static VisualElement Get(NavigationPage page, VisualElement host, VisualElement? former = null)
    {
        if (page.View is VisualElement view && IsFrom(host, view))
        {
            return view;
        }

        view = former ?? Create(page, host);
        view.BindingContext = page.ViewModel;
        view.SetValue(HostProperty, host);
        page.View = view;
        return view;
    }

    /// <summary>
    /// Gets whether a host shows an element as the view of a page.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <returns><c>true</c>, if the host has made it.</returns>
    public static bool IsFrom(VisualElement host, VisualElement element)
    {
        return ReferenceEquals(element.GetValue(HostProperty), host);
    }

    public static InvalidOperationException CannotShow(VisualElement view, NavigationPage page, string reason)
    {
        page.View = null;
        return new InvalidOperationException($"The view {view.GetType()} of {page.ViewModel.GetType()} {reason}");
    }

    /// <summary>
    /// Finds the template selector of a host, or of the nearest host around it.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <returns>The template selector, if there is one.</returns>
    public static DataTemplateSelector? FindTemplateSelector(Element host)
    {
        for (var element = host; element != null; element = element.Parent)
        {
            var selector = element switch
            {
                NavigationHost navigationHost => navigationHost.ViewTemplateSelector,
                NavigationHostPage navigationHostPage => navigationHostPage.ViewTemplateSelector,
                _ => null,
            };
            if (selector != null)
            {
                return selector;
            }
        }

        return null;
    }

    private static VisualElement Create(NavigationPage page, VisualElement host)
    {
        var viewModel = page.ViewModel;
        var view = page.CreateView() ?? FindTemplateSelector(host)?.SelectTemplate(viewModel, host)?.CreateContent();
        return view switch
        {
            VisualElement element => element,
            null => throw new InvalidOperationException($"There is no view for {viewModel.GetType()}. Add one with {nameof(NavigationBuilder)}.{nameof(NavigationBuilder.AddView)}, let the generator do it, or set {nameof(NavigationHost.ViewTemplateSelector)}."),
            Window => throw new InvalidOperationException($"The view {view.GetType()} of {viewModel.GetType()} is a window. A view is a page or a view of MAUI, also when it is shown as a dialog."),
            _ => throw new InvalidOperationException($"The view {view.GetType()} of {viewModel.GetType()} is not a page or a view of MAUI."),
        };
    }
}
