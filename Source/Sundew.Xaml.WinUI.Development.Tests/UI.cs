// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UI.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.WinUI.Development.Tests;

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
#if SUNDEW_WINUI
using Microsoft.UI.Xaml;
#else
using global::Uno.UI.Hosting;
#endif

/// <summary>
/// Runs tests on the UI thread of an app that is started once.
/// </summary>
public static class UI
{
    private static readonly Lazy<Task<DispatcherQueue>> Dispatcher = new(Start);

    public static async Task Run(Func<Task> test)
    {
        var dispatcher = await Dispatcher.Value.WaitAsync(TimeSpan.FromSeconds(60));
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        dispatcher.TryEnqueue(async () =>
        {
            try
            {
                await test();
                completion.SetResult();
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        await completion.Task.WaitAsync(TimeSpan.FromSeconds(20));
    }

    /// <summary>
    /// Waits until the framework has carried out what was asked of it, layout included.
    /// </summary>
    /// <returns>A task.</returns>
    public static async Task Idle()
    {
        for (var i = 0; i < 3; i++)
        {
            var completion = new TaskCompletionSource();
            DispatcherQueue.GetForCurrentThread().TryEnqueue(DispatcherQueuePriority.Low, completion.SetResult);
            await completion.Task;
            await Task.Delay(10);
        }
    }

    public static async Task Until(Func<bool> condition)
    {
        for (var i = 0; i < 300 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        await Idle();
    }

    private static Task<DispatcherQueue> Start()
    {
        var completion = new TaskCompletionSource<DispatcherQueue>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                RunApp(() => completion.TrySetResult(DispatcherQueue.GetForCurrentThread()));
            }
            catch (Exception exception)
            {
                completion.TrySetException(exception);
            }
        })
        {
            IsBackground = true,
        };
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }

    private static void RunApp(Action launched)
    {
#if SUNDEW_WINUI
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(_ =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            var app = new App(launched);
            GC.KeepAlive(app);
        });
#else
        UnoPlatformHostBuilder.Create().App(() => new App(launched)).UseWin32().Build().Run();
#endif
    }
}
