// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ServiceProvider.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester.Navigation;

using System;

/// <summary>
/// The view models of the demo only take what navigation gives them, so there are no services.
/// </summary>
public sealed class ServiceProvider : IServiceProvider
{
    public object? GetService(Type serviceType) => null;
}
