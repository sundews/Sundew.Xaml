// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationDemoTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Maui.Development.Tests.Navigation;

using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.Maui.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;
using Sundew.Xaml.Development.Tests.Navigation;
using TUnit.Core;

/// <summary>
/// The demo as its user sees it. Set NAVIGATION_SCREENSHOTS to a folder to get pictures of it.
/// </summary>
[NotInParallel]
public class NavigationDemoTests
{
    [Test]
    [Arguments(0)]
    [Arguments(10)]
    public Task Demo_When_ItIsUsedAndClosedAndOpenedAgain_Then_ItShouldGoOnWhereItWas(int cacheCapacity) => UI.Run(async () =>
    {
        var store = new MemoryStore();
        var (window, demo) = await Open(store, cacheCapacity);
        NavigationFixture.Named<Entry>(demo.CurrentPage, "Filter").Text = "101";
        await UI.Idle();
        await Save(window, $"orders-{cacheCapacity}");
        await NavigationFixture.Click(NavigationFixture.Descendants(demo.CurrentPage).OfType<Button>().First(x => x.Text == "Order 1010"));
        await Shown(demo, "Order 1010");
        NavigationFixture.Named<Entry>(demo.CurrentPage, "Note").Text = "Fragile & heavy";
        NavigationFixture.Named<Picker>(demo.CurrentPage, "Lines").SelectedIndex = 3;
        await NavigationFixture.Click(NavigationFixture.Named<Button>(demo.CurrentPage, "PickColor"));
        await Shown(demo, "Pick a color");
        await Save(window, $"color-{cacheCapacity}");
        await NavigationFixture.Click(NavigationFixture.Descendants(demo.CurrentPage).OfType<Button>().First(x => x.Text == "Crimson"));
        await Shown(demo, "Order 1010");
        NavigationFixture.Named<Label>(demo.CurrentPage, "Color").Text.Should().Be("Crimson");
        await NavigationFixture.Click(NavigationFixture.Named<Button>(demo.CurrentPage, "Delete"));
        await Task.Delay(300);
        await Save(window, $"dialog-{cacheCapacity}");
        await NavigationFixture.Close(window);

        var (secondWindow, secondDemo) = await Open(store, cacheCapacity);
        NavigationFixture.Named<Entry>(secondDemo.CurrentPage, "Note").Text.Should().Be("Fragile & heavy");
        NavigationFixture.Named<Picker>(secondDemo.CurrentPage, "Lines").SelectedIndex.Should().Be(3);
        NavigationFixture.Named<Label>(secondDemo.CurrentPage, "Color").Text.Should().Be("Crimson");
        secondDemo.Session.Navigator.CurrentPage!.Dialogs.Should().HaveCount(1, "the dialog is part of the session");
        await secondDemo.Session.GoBackAsync();
        await UI.Idle();
        secondDemo.Session.Navigator.CurrentPage!.Dialogs.Should().BeEmpty();
        await Save(secondWindow, $"restored-{cacheCapacity}");
        await secondDemo.Session.GoBackAsync();
        await Shown(secondDemo, "Orders");
        NavigationFixture.Named<Entry>(secondDemo.CurrentPage, "Filter").Text.Should().Be("101");
        secondDemo.Session.CanGoBack.Should().BeFalse();
        await NavigationFixture.Click(NavigationFixture.Named<Button>(secondDemo.CurrentPage, "OpenWorkspace"));
        await Shown(secondDemo, "Two navigators");
        await Save(secondWindow, $"workspace-{cacheCapacity}");
        await NavigationFixture.Close(secondWindow);
    });

    private static async Task Shown(NavigationDemo demo, string title)
    {
        await UI.Until(() => demo.CurrentPage.Title == title && demo.CurrentPage.IsLoaded);
        demo.CurrentPage.Title.Should().Be(title);
        await Task.Delay(400);
    }

    private static async Task<(Window Window, NavigationDemo Demo)> Open(INavigationStore store, int cacheCapacity)
    {
        var demo = new NavigationDemo(store, cacheCapacity);
        var window = new Window(demo) { Title = "Demo", Width = 700, Height = 800 };
        await NavigationFixture.Open(window);
        await demo.Restoring;
        await UI.Idle();
        return (window, demo);
    }

    private static async Task Save(Window window, string name)
    {
        if (Environment.GetEnvironmentVariable("NAVIGATION_SCREENSHOTS") is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
            var bitmap = new RenderTargetBitmap();
            await bitmap.RenderAsync(((Microsoft.UI.Xaml.Window)window.Handler!.PlatformView!).Content);
            var pixels = (await bitmap.GetPixelsAsync()).ToArray();

            // Width and height, then blue, green, red and alpha.
            using var file = new BinaryWriter(File.Create(Path.Combine(folder, name + ".bgra")));
            file.Write(bitmap.PixelWidth);
            file.Write(bitmap.PixelHeight);
            file.Write(pixels);
        }
    }
}
