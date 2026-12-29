// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PhoneLifetime.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tests.Navigation;

using System;
using System.Reflection;
using global::Avalonia;
using global::Avalonia.Controls.ApplicationLifetimes;

/// <summary>
/// The feature a phone has to tell that the app goes to the background. Avalonia lets only its own platforms provide it, hence the proxy and the reflection.
/// </summary>
public class PhoneLifetime : DispatchProxy, IDisposable
{
    private EventHandler<ActivatedEventArgs>? deactivated;
    private IDisposable? scope;

    public static PhoneLifetime Create()
    {
        var lifetime = Create<IActivatableLifetime, PhoneLifetime>();
        var phoneLifetime = (PhoneLifetime)lifetime;
        var locator = typeof(AvaloniaObject).Assembly.GetType("Avalonia.AvaloniaLocator", true)!;
        phoneLifetime.scope = (IDisposable)locator.GetMethod("EnterScope")!.Invoke(null, null)!;
        var mutable = locator.GetProperty("CurrentMutable")!.GetValue(null)!;
        var registration = locator.GetMethod("Bind")!.MakeGenericMethod(typeof(IActivatableLifetime)).Invoke(mutable, null)!;
        registration.GetType().GetMethod("ToConstant")!.MakeGenericMethod(typeof(IActivatableLifetime)).Invoke(registration, [lifetime]);
        return phoneLifetime;
    }

    public void EnterBackground()
    {
        this.deactivated?.Invoke(this, new ActivatedEventArgs(ActivationKind.Background));
    }

    public void Dispose()
    {
        this.scope?.Dispose();
        GC.SuppressFinalize(this);
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        switch (targetMethod?.Name)
        {
            case "add_Deactivated":
                this.deactivated += (EventHandler<ActivatedEventArgs>)args![0]!;
                break;
            case "remove_Deactivated":
                this.deactivated -= (EventHandler<ActivatedEventArgs>)args![0]!;
                break;
        }

        return targetMethod?.ReturnType == typeof(bool) ? false : null;
    }
}
