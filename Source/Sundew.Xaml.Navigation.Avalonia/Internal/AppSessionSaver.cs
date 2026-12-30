// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AppSessionSaver.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Logging;
using Sundew.Navigation;

/// <summary>
/// Also saves the session when the app goes to the background.
/// </summary>
internal sealed class AppSessionSaver : SessionSaver
{
    private readonly IActivatableLifetime? lifetime;

    public AppSessionSaver(NavigationSession session)
        : base(session)
    {
        this.lifetime = Application.Current?.TryGetFeature(typeof(IActivatableLifetime)) as IActivatableLifetime;
        if (this.lifetime != null)
        {
            this.lifetime.Deactivated += this.OnDeactivated;
        }
    }

    protected override void Detach()
    {
        if (this.lifetime != null)
        {
            this.lifetime.Deactivated -= this.OnDeactivated;
        }
    }

    protected override void Log(Exception exception)
    {
        Logger.TryGet(LogEventLevel.Error, "Navigation")?.Log(this.Session, "The navigation session could not be saved: {Exception}", exception);
    }

    private void OnDeactivated(object? sender, ActivatedEventArgs e)
    {
        if (e.Kind == ActivationKind.Background)
        {
            this.Save();
        }
    }
}
