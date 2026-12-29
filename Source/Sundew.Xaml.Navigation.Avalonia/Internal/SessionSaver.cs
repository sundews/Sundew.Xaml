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
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Logging;
using Sundew.Navigation;

/// <summary>
/// Saves the session when the app goes to the background, where a phone can kill it without a word, and when it is disposed because the host goes away.
/// </summary>
internal sealed class SessionSaver : IDisposable
{
    private readonly NavigationSession session;
    private readonly IActivatableLifetime? lifetime;

    public SessionSaver(NavigationSession session)
    {
        this.session = session;
        this.lifetime = Application.Current?.TryGetFeature(typeof(IActivatableLifetime)) as IActivatableLifetime;
        if (this.lifetime != null)
        {
            this.lifetime.Deactivated += this.OnDeactivated;
        }
    }

    public void Dispose()
    {
        if (this.lifetime != null)
        {
            this.lifetime.Deactivated -= this.OnDeactivated;
        }

        this.Save();
    }

    private void OnDeactivated(object? sender, ActivatedEventArgs e)
    {
        if (e.Kind == ActivationKind.Background)
        {
            this.Save();
        }
    }

    private Task StartSaving()
    {
        // A store that comes back to this thread after an await would wait for it forever, since it is blocked until the store is done.
        var synchronizationContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            return this.session.SaveAsync().AsTask();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(synchronizationContext);
        }
    }

    private async void Save()
    {
        try
        {
            if (OperatingSystem.IsBrowser())
            {
                await this.session.SaveAsync();
            }
            else
            {
                // The process can be gone as soon as this returns.
                this.StartSaving().GetAwaiter().GetResult();
            }
        }
        catch (Exception exception)
        {
            Logger.TryGet(LogEventLevel.Error, "Navigation")?.Log(this.session, "The navigation session could not be saved: {Exception}", exception);
        }
    }
}
