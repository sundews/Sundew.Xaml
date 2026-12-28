// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FileNavigationStore.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Stores the session in a file. The file is replaced as a whole, so it is never left half written.
/// </summary>
public sealed class FileNavigationStore : INavigationStore, IDisposable
{
    private readonly SemaphoreSlim semaphore = new(1, 1);
    private readonly string path;
    private int lastSave;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileNavigationStore"/> class.
    /// </summary>
    /// <param name="path">The path of the file. Its directory is created when it does not exist.</param>
    public FileNavigationStore(string path)
    {
        this.path = Path.GetFullPath(path);
    }

    /// <inheritdoc/>
    public async ValueTask<string?> LoadAsync(CancellationToken cancellationToken)
    {
        await this.semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return File.Exists(this.path) ? await File.ReadAllTextAsync(this.path, cancellationToken).ConfigureAwait(false) : null;
        }
        finally
        {
            this.semaphore.Release();
        }
    }

    /// <inheritdoc/>
    public async ValueTask SaveAsync(string session, CancellationToken cancellationToken)
    {
        var save = Interlocked.Increment(ref this.lastSave);
        await this.semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (save != Volatile.Read(ref this.lastSave))
            {
                // A newer session waits to be saved.
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(this.path)!);
            var temporaryPath = this.path + ".tmp";
            await File.WriteAllTextAsync(temporaryPath, session, cancellationToken).ConfigureAwait(false);
            File.Move(temporaryPath, this.path, true);
        }
        finally
        {
            this.semaphore.Release();
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        this.semaphore.Dispose();
    }
}
