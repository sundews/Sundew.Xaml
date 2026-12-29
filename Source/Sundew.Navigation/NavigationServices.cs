// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationServices.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;
using System.ComponentModel;

/// <summary>
/// Gets services for generated factories. Only generated code uses this.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class NavigationServices
{
    /// <summary>
    /// Gets a service.
    /// </summary>
    /// <typeparam name="TService">The type of the service.</typeparam>
    /// <param name="services">The services.</param>
    /// <param name="requestedBy">The type that needs the service.</param>
    /// <returns>The service.</returns>
    /// <exception cref="InvalidOperationException">The service is missing.</exception>
    public static TService GetRequired<TService>(IServiceProvider services, Type requestedBy)
        where TService : class
    {
        return (TService?)services.GetService(typeof(TService))
            ?? throw new InvalidOperationException($"{requestedBy} needs the service {typeof(TService)}, which the service provider does not have.");
    }
}
