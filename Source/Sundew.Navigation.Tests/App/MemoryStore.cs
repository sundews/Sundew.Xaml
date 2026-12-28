// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MemoryStore.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests.App;

using System.Threading;
using System.Threading.Tasks;

public sealed class MemoryStore : INavigationStore
{
    public string? Session { get; set; }

    public Task Loading { get; set; } = Task.CompletedTask;

    public async ValueTask<string?> LoadAsync(CancellationToken cancellationToken)
    {
        await this.Loading;
        return this.Session;
    }

    public ValueTask SaveAsync(string session, CancellationToken cancellationToken)
    {
        this.Session = session;
        return ValueTask.CompletedTask;
    }
}
