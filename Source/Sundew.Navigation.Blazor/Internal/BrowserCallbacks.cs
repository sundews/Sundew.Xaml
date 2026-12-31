// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BrowserCallbacks.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Internal;

using System;
using System.Threading.Tasks;
using Microsoft.JSInterop;

/// <summary>
/// What the script calls.
/// </summary>
/// <param name="save">Saves the session.</param>
public sealed class BrowserCallbacks(Func<Task> save)
{
    /// <summary>
    /// Saves the session. Called when the tab is hidden or the document goes away.
    /// </summary>
    /// <returns>A task that completes when the session is saved.</returns>
    [JSInvokable]
    public Task SaveAsync() => save();
}
