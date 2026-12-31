// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationHost.razor.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Sundew.Navigation.Blazor.Internal;
using IComponent = Microsoft.AspNetCore.Components.IComponent;

/// <summary>
/// Shows the current page of a navigator. The view is the component added for the view model, or comes from <see cref="ViewTemplate"/>.
/// </summary>
/// <remarks>
/// The page cache keeps view models. Their components are created again, as it is usual in Blazor, so what should last belongs to the view model.
/// A <see cref="BrowserHistory"/> connects the navigators with the browser, and saves the session.
/// </remarks>
public sealed partial class NavigationHost : ComponentBase, IAsyncDisposable
{
    private readonly List<NavigationDialog> dialogs = new();
    private INavigator? connectedNavigator;
    private NavigationPage? page;
    private RenderFragment? view;
    private string pageClass = string.Empty;
    private ElementReference pageElement;
    private bool isPageNew;
    private bool isDisposed;
    private NavigationModule? module;

    /// <summary>
    /// Gets or sets the navigator whose current page is shown.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public INavigator? Navigator { get; set; }

    /// <summary>
    /// Gets or sets the CSS class that animates a page when it comes, or <c>null</c> for no animation: <c>sundew-fade</c>, <c>sundew-slide</c>, or one of the app.
    /// The page also has <c>sundew-forward</c>, <c>sundew-back</c> or <c>sundew-replace</c>, so going back can play it in reverse.
    /// </summary>
    [Parameter]
    public string? Transition { get; set; } = "sundew-fade";

    /// <summary>
    /// Gets or sets what shows a view model that has no component of its own.
    /// </summary>
    [Parameter]
    public RenderFragment<object>? ViewTemplate { get; set; }

    /// <summary>
    /// Gets or sets other attributes of the element.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    [Inject]
    private IJSRuntime JSRuntime { get; set; } = null!;

    private string CssClass => this.AdditionalAttributes?.TryGetValue("class", out var cssClass) == true ? $"sundew-navigation-host {cssClass}" : "sundew-navigation-host";

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        this.isDisposed = true;
        this.Disconnect();
        if (this.module != null)
        {
            await this.module.DisposeAsync();
        }
    }

    internal void AddDialog(NavigationDialog dialog)
    {
        this.dialogs.Add(dialog);
        this.Refresh();
    }

    internal void RemoveDialog(NavigationDialog dialog)
    {
        this.dialogs.Remove(dialog);
        this.Refresh();
    }

    /// <inheritdoc/>
    protected override void OnParametersSet()
    {
        if (this.connectedNavigator == this.Navigator)
        {
            return;
        }

        this.Disconnect();
        this.connectedNavigator = this.Navigator;
        if (this.connectedNavigator is { } navigator)
        {
            navigator.Navigated += this.OnNavigated;
            navigator.PropertyChanged += this.OnNavigatorPropertyChanged;
            this.Show(navigator.CurrentPage, null);
        }
    }

    /// <inheritdoc/>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (this.isPageNew)
        {
            this.isPageNew = false;
            this.module ??= new NavigationModule(this.JSRuntime);
            await this.module.FocusPageAsync(this.pageElement);
        }
    }

    private static string GetDirection(NavigationMode mode)
    {
        return mode switch
        {
            NavigationMode.Back or NavigationMode.Close => "sundew-back",
            NavigationMode.Replace => "sundew-replace",
            _ => "sundew-forward",
        };
    }

    private void Disconnect()
    {
        if (this.connectedNavigator is { } navigator)
        {
            navigator.Navigated -= this.OnNavigated;
            navigator.PropertyChanged -= this.OnNavigatorPropertyChanged;
            this.connectedNavigator = null;
        }

        this.LeavePage();
    }

    private void OnNavigated(object? sender, NavigatedEventArgs e)
    {
        this.Show(this.connectedNavigator?.CurrentPage, e.Mode);
    }

    private void OnNavigatorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // A session that could not be restored leaves no page. Any other change is followed by Navigated, which tells how to get there.
        if (e.PropertyName == nameof(INavigator.CurrentPage) && this.connectedNavigator?.CurrentPage == null)
        {
            this.Show(null, null);
        }
    }

    private void Show(NavigationPage? newPage, NavigationMode? mode)
    {
        if (this.page == newPage)
        {
            return;
        }

        // When the app starts there is nothing to come from, and the keyboard belongs to the browser.
        var isReplacing = this.page != null;
        this.LeavePage();
        try
        {
            this.view = newPage == null ? null : this.GetView(newPage);
            this.page = newPage;
            this.isPageNew = isReplacing;
            this.pageClass = isReplacing && mode is { } newMode && this.Transition is { } transition ? $"sundew-navigation-page {transition} {GetDirection(newMode)}" : "sundew-navigation-page";
        }
        finally
        {
            // The page before is not the current one any more, so it does not stay, also when there is no view.
            this.Refresh();
        }

        if (newPage != null)
        {
            newPage.Host = this;
        }
    }

    private RenderFragment GetView(NavigationPage newPage)
    {
        var viewModel = newPage.ViewModel;
        var template = newPage.CreateView() switch
        {
            null => this.ViewTemplate ?? throw new InvalidOperationException($"There is no view for {viewModel.GetType()}. Add one with {nameof(ComponentViewExtensions.AddComponent)}, let the generator do it, or set {nameof(this.ViewTemplate)}."),
            RenderFragment<object> fragment => fragment,
            IComponent component => throw new InvalidOperationException($"The view {component.GetType()} of {viewModel.GetType()} was created by the app, but only Blazor can create a component that is shown. Use {nameof(ComponentViewExtensions.AddComponent)}."),
            { } other => throw new InvalidOperationException($"The view {other.GetType()} of {viewModel.GetType()} is not a {typeof(RenderFragment<object>)}."),
        };
        return template(viewModel);
    }

    private void LeavePage()
    {
        var leaving = this.page;
        this.page = null;
        this.view = null;
        if (leaving?.Host == this)
        {
            leaving.Host = null;
        }
    }

    private void Refresh()
    {
        if (!this.isDisposed)
        {
            // An app may navigate on another thread than the one that draws.
            _ = this.InvokeAsync(this.StateHasChanged);
        }
    }
}
