// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Headless.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tests;

using System;
using System.Threading;
using System.Threading.Tasks;
using global::Avalonia;
using global::Avalonia.Headless;
using Sundew.Xaml.Avalonia.Development.Tester;

/// <summary>
/// Runs tests on the one Avalonia UI thread a headless session has, with the tester's own application, so that its
/// theme and styles are those the user sees. Drawn with Skia, so that frames can be captured for the article.
/// </summary>
public static class Headless
{
    private static readonly Lazy<HeadlessUnitTestSession> Session =
        new(() => HeadlessUnitTestSession.StartNew(typeof(Headless)), LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Builds the application the session runs. Found by the session by its name.
    /// </summary>
    /// <returns>The application builder.</returns>
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UseSkia()
            .WithInterFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }

    /// <summary>
    /// Runs <paramref name="test"/> on the UI thread.
    /// </summary>
    /// <param name="test">The test.</param>
    /// <returns>A task that completes with the test.</returns>
    public static Task Run(Func<Task> test)
    {
        return Session.Value.Dispatch(
            async () =>
            {
                await test();
                return true;
            },
            CancellationToken.None);
    }
}
