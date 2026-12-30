// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Phone.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

#if !SUNDEW_WINUI
namespace Sundew.Xaml.WinUI.Development.Tests;

using System;
using System.Reflection;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Core;
using Windows.UI.Core;

/// <summary>
/// Does what only a phone does. Uno keeps that to itself, hence the reflection.
/// </summary>
internal static class Phone
{
    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;

    public static bool IsListenedTo => (bool)typeof(SystemNavigationManager).GetProperty("HasBackRequestedSubscribers", Internal)!.GetValue(SystemNavigationManager.GetForCurrentView())!;

    public static bool RequestBack()
    {
        return (bool)typeof(SystemNavigationManager).GetMethod("RequestBack", Internal)!.Invoke(SystemNavigationManager.GetForCurrentView(), null)!;
    }

    public static void EnterBackground()
    {
        var args = Activator.CreateInstance(typeof(EnteredBackgroundEventArgs), Internal, null, [new Action(() => { })], null);
        typeof(CoreApplication).GetMethod("RaiseEnteredBackground", Internal)!.Invoke(null, [args]);
    }
}
#endif
