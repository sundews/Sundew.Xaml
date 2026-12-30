// --------------------------------------------------------------------------------------------------------------------
// <copyright file="App.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Maui.Development.Tests;

using Microsoft.Maui;
using Microsoft.Maui.Controls;

/// <summary>
/// The app the tests run in.
/// </summary>
public sealed partial class App : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        // Keeps the app going between the tests, which close their windows.
        return new Window(new ContentPage()) { Title = "Sundew.Xaml tests", Width = 300, Height = 100 };
    }
}
