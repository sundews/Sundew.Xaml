// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RouteRelease.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System;

internal static class RouteRelease
{
    public static void Release<TViewModel>(TViewModel viewModel, Action<TViewModel>? releaser)
    {
        if (releaser != null)
        {
            releaser(viewModel);
        }
        else
        {
            (viewModel as IDisposable)?.Dispose();
        }
    }
}
