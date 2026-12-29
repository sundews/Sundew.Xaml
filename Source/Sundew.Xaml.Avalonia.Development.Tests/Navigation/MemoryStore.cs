// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MemoryStore.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tests.Navigation;

using System.Threading;
using System.Threading.Tasks;
using Sundew.Navigation;

public sealed class MemoryStore : INavigationStore
{
    public string? Session { get; set; }

    public int Saves { get; private set; }

    /// <summary>
    /// Gets or sets a value indicating whether saving takes its time and goes on where it was called, as a store of an app may do.
    /// </summary>
    public bool IsSlow { get; set; }

    public ValueTask<string?> LoadAsync(CancellationToken cancellationToken)
    {
        return ValueTask.FromResult(this.Session);
    }

    public async ValueTask SaveAsync(string session, CancellationToken cancellationToken)
    {
        if (this.IsSlow)
        {
            await Task.Delay(20, cancellationToken);
        }

        this.Session = session;
        this.Saves++;
    }
}
