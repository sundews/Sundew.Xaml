// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FileNavigationStoreTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests;

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Navigation.Tests.App;
using TUnit.Core;

public class FileNavigationStoreTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "Sundew.Navigation.Tests", Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(this.directory, "state", "session.json");

    public void Dispose()
    {
        if (Directory.Exists(this.directory))
        {
            Directory.Delete(this.directory, true);
        }
    }

    [Test]
    public async Task LoadAsync_When_NothingWasSaved_Then_ItShouldBeNull()
    {
        using var store = new FileNavigationStore(this.FilePath);

        (await store.LoadAsync(CancellationToken.None)).Should().BeNull();
    }

    [Test]
    public async Task SaveAsync_When_ManySavesRunAtOnce_Then_TheLastOneShouldBeInTheFile()
    {
        using var store = new FileNavigationStore(this.FilePath);

        await Task.WhenAll(Enumerable.Range(1, 50).Select(x => store.SaveAsync($"session {x}", CancellationToken.None).AsTask()));

        using var secondStore = new FileNavigationStore(this.FilePath);
        (await secondStore.LoadAsync(CancellationToken.None)).Should().Be("session 50");
        Directory.GetFiles(Path.GetDirectoryName(this.FilePath)!).Should().ContainSingle();
    }

    [Test]
    public void SaveAsync_When_TheHostBlocksOnItOnTheUiThread_Then_ItShouldFinish()
    {
        using var store = new FileNavigationStore(this.FilePath);
        var app = new NavigationApp(0, null, builder => builder.WithStore(store));
        app.OpenOrder(1).GetAwaiter().GetResult();
        var context = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new BlockedContext());
        try
        {
            app.Session.SaveAsync().AsTask().Wait(TimeSpan.FromSeconds(10)).Should().BeTrue();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(context);
        }

        File.Exists(this.FilePath).Should().BeTrue();
    }

    /// <summary>
    /// A UI thread that is busy closing the app: what is posted to it never runs.
    /// </summary>
    private sealed class BlockedContext : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state)
        {
        }
    }
}
