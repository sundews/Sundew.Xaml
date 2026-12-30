// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SessionSaver.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Navigation;

/// <summary>
/// Saves the session when it is disposed because the host goes away. A framework adds when the app goes to the background, where a phone can kill it without a word.
/// </summary>
internal abstract class SessionSaver : IDisposable
{
    protected SessionSaver(NavigationSession session)
    {
        this.Session = session;
    }

    protected NavigationSession Session { get; }

    public void Dispose()
    {
        this.Detach();
        this.Save();
    }

    /// <summary>
    /// Stops listening to the app.
    /// </summary>
    protected abstract void Detach();

    protected abstract void Log(Exception exception);

    protected async void Save()
    {
        try
        {
            if (OperatingSystem.IsBrowser())
            {
                await this.Session.SaveAsync();
            }
            else
            {
                // The process can be gone as soon as this returns.
                this.StartSaving().GetAwaiter().GetResult();
            }
        }
        catch (Exception exception)
        {
            this.Log(exception);
        }
    }

    private Task StartSaving()
    {
        // A store that comes back to this thread after an await would wait for it forever, since it is blocked until the store is done.
        var synchronizationContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            return this.Session.SaveAsync().AsTask();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(synchronizationContext);
        }
    }
}
