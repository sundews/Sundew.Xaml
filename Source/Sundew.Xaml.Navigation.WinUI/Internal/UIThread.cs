// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UIThread.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using System;
using Microsoft.UI.Dispatching;

/// <summary>
/// The UI thread, for the code that all frameworks share.
/// </summary>
internal static class UIThread
{
    public static void Post(Action action)
    {
        DispatcherQueue.GetForCurrentThread().TryEnqueue(() => action());
    }
}
