// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UI.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tests;

using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

/// <summary>
/// Runs asynchronous tests on the UI thread of an app that is started once.
/// </summary>
public static class UI
{
    private static readonly Lazy<Application> App = new(Start);

    public static Application Application => App.Value;

    public static async Task Run(Func<Task> test)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = Application.Dispatcher.BeginInvoke(async () =>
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
    /// Waits until the framework has carried out what was asked of it, layout and input included.
    /// </summary>
    /// <returns>A task.</returns>
    public static async Task Idle()
    {
        for (var i = 0; i < 3; i++)
        {
            await Dispatcher.Yield(DispatcherPriority.ContextIdle);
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

    private static Application Start()
    {
        var completion = new TaskCompletionSource<Application>();
        var thread = new Thread(() =>
        {
            var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            completion.SetResult(application);
            Dispatcher.Run();
        })
        {
            IsBackground = true,
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task.Result;
    }
}
