// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogContainer.razor.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Internal;

using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

/// <summary>
/// The element around the pages of a dialog. The browser keeps the keyboard in it and the page below out of reach.
/// </summary>
public sealed partial class DialogContainer : ComponentBase, IAsyncDisposable
{
    private ElementReference element;
    private NavigationModule? module;
    private IJSObjectReference? shown;
    private DotNetObjectReference<DialogContainer>? reference;
    private bool isDisposed;

    /// <summary>
    /// Gets or sets the dialog.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public NavigationDialog Dialog { get; set; } = null!;

    /// <summary>
    /// Gets or sets the transition of the host inside.
    /// </summary>
    [Parameter]
    public string? Transition { get; set; }

    /// <summary>
    /// Gets or sets what shows a view model that has no component of its own.
    /// </summary>
    [Parameter]
    public RenderFragment<object>? ViewTemplate { get; set; }

    [Inject]
    private IJSRuntime JSRuntime { get; set; } = null!;

    /// <summary>
    /// Closes the dialog. Called for Escape.
    /// </summary>
    /// <returns>A task that completes when it was tried.</returns>
    [JSInvokable]
    public async Task CloseAsync()
    {
        await this.InvokeAsync(async () => await this.Dialog.CloseAsync());
    }

    /// <summary>
    /// Goes back in the dialog, or closes it. Called for the back button of a phone.
    /// </summary>
    /// <returns>A task that completes when it was tried.</returns>
    [JSInvokable]
    public async Task GoBackAsync()
    {
        await this.InvokeAsync(async () => await this.Dialog.Navigator.Session.GoBackAsync());
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        this.isDisposed = true;
        await NavigationModule.DisposeAsync(this.shown);
        this.reference?.Dispose();
        if (this.module != null)
        {
            await this.module.DisposeAsync();
        }
    }

    /// <inheritdoc/>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            this.module = new NavigationModule(this.JSRuntime);
            this.reference = DotNetObjectReference.Create(this);
            this.shown = await this.module.ShowDialogAsync(this.element, this.reference);
            if (this.isDisposed)
            {
                await NavigationModule.DisposeAsync(this.shown);
            }
        }
    }
}
