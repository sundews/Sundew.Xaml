// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationModule.cs" company="Sundews">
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
/// The script of this package.
/// </summary>
/// <param name="jsRuntime">The JavaScript runtime.</param>
internal sealed class NavigationModule(IJSRuntime jsRuntime) : IAsyncDisposable
{
    public const string Path = "./_content/Sundew.Navigation.Blazor/navigation.js";
    private Task<IJSObjectReference>? module;

    public static async ValueTask DisposeAsync(IJSObjectReference? handle)
    {
        if (handle == null)
        {
            return;
        }

        try
        {
            await handle.InvokeVoidAsync("dispose");
            await handle.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The tab is gone, and everything in it.
        }
        catch (OperationCanceledException)
        {
            // So is this.
        }
        catch (JSException)
        {
            // A hybrid app has loaded its document again, and only the new one is left.
        }
    }

    public async ValueTask<BrowserConnection> ConnectAsync(DotNetObjectReference<BrowserCallbacks> callbacks)
    {
        return new BrowserConnection(await (await this.GetAsync()).InvokeAsync<IJSObjectReference>("connect", callbacks));
    }

    public async ValueTask FocusPageAsync(ElementReference page)
    {
        try
        {
            await (await this.GetAsync()).InvokeVoidAsync("focusPage", page);
        }
        catch (JSDisconnectedException)
        {
            // Nobody is there to use the keyboard.
        }
    }

    public async ValueTask<IJSObjectReference> ShowDialogAsync(ElementReference element, DotNetObjectReference<DialogContainer> container)
    {
        return await (await this.GetAsync()).InvokeAsync<IJSObjectReference>("showDialog", element, container);
    }

    public async ValueTask DisposeAsync()
    {
        if (this.module is { IsCompletedSuccessfully: true })
        {
            try
            {
                await (await this.module).DisposeAsync();
            }
            catch (Exception exception) when (exception is JSException or JSDisconnectedException or OperationCanceledException)
            {
                // The document that had it is gone.
            }
        }
    }

    private Task<IJSObjectReference> GetAsync()
    {
        return this.module ??= jsRuntime.InvokeAsync<IJSObjectReference>("import", Path).AsTask();
    }
}
