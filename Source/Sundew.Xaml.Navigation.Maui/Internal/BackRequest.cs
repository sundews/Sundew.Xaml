// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BackRequest.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Navigation.Internal;

using Sundew.Navigation;

/// <summary>
/// Carries out the back request of a platform.
/// </summary>
internal static class BackRequest
{
    public static bool Start(NavigationSession session)
    {
        if (!session.CanGoBack)
        {
            return false;
        }

        Run(session);
        return true;

        static async void Run(NavigationSession session) => await session.GoBackAsync();
    }
}
