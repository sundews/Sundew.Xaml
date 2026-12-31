// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BrowserNavigationStore.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.JSInterop;

/// <summary>
/// Stores the session in the storage of the browser. Anyone who uses the browser can read and change it, so state and parameters should not hold secrets.
/// </summary>
/// <param name="jsRuntime">The JavaScript runtime.</param>
/// <param name="storage">The storage.</param>
/// <param name="key">The key in the storage, which all apps at the same origin share.</param>
public sealed class BrowserNavigationStore(IJSRuntime jsRuntime, BrowserStorage storage = BrowserStorage.Session, string key = "sundew-navigation") : INavigationStore
{
    private readonly string storageName = storage switch
    {
        BrowserStorage.Session => "sessionStorage",
        BrowserStorage.Local => "localStorage",
        _ => throw new ArgumentOutOfRangeException(nameof(storage), storage, null),
    };

    /// <inheritdoc/>
    public ValueTask<string?> LoadAsync(CancellationToken cancellationToken)
    {
        return jsRuntime.InvokeAsync<string?>(this.storageName + ".getItem", cancellationToken, key);
    }

    /// <inheritdoc/>
    public ValueTask SaveAsync(string session, CancellationToken cancellationToken)
    {
        var identifier = this.storageName + ".setItem";
        if (jsRuntime is IJSInProcessRuntime inProcessRuntime)
        {
            // The document can be gone right after this.
            inProcessRuntime.InvokeVoid(identifier, key, session);
            return ValueTask.CompletedTask;
        }

        return jsRuntime.InvokeVoidAsync(identifier, cancellationToken, key, session);
    }
}
