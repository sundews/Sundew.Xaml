// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationDemoTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.WinUI.Development.Tests.Navigation;

using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;
using Sundew.Xaml.Development.Tests.Navigation;
using TUnit.Core;
using Windows.Graphics;

/// <summary>
/// The demo as its user sees it. Set NAVIGATION_SCREENSHOTS to a folder to get pictures of it.
/// </summary>
[NotInParallel]
public class NavigationDemoTests
{
    [Test]
    [Arguments(0, false)]
    [Arguments(0, true)]
    [Arguments(10, false)]
    public Task Demo_When_ItIsUsedAndClosedAndOpenedAgain_Then_ItShouldGoOnWhereItWas(int cacheCapacity, bool useOverlay) => UI.Run(async () =>
    {
        var store = new MemoryStore();
        var (window, demo) = await Open(store, cacheCapacity);
        NavigationFixture.Named<ComboBox>(demo, "TransitionSelector").SelectedIndex = 2;
        NavigationFixture.Named<CheckBox>(demo, "UseOverlay").IsChecked = useOverlay;
        NavigationFixture.Named<TextBox>(demo, "Filter").Text = "101";
        await UI.Idle();
        await Save(demo, $"orders-{cacheCapacity}");
        await NavigationFixture.Click(NavigationFixture.Descendants(demo).OfType<Button>().First(x => x.Tag is "Order"));
        NavigationFixture.Named<TextBlock>(demo, "Title").Text.Should().Be("Order 1010");
        NavigationFixture.Named<TextBox>(demo, "Note").Text = "Fragile & heavy";
        NavigationFixture.Named<ListView>(demo, "Lines").SelectedIndex = 3;
        await NavigationFixture.Click(NavigationFixture.Named<Button>(demo, "PickColor"));
        await Save(demo, $"color-{cacheCapacity}");
        await NavigationFixture.Click(NavigationFixture.Descendants(demo).OfType<Button>().First(x => x.Tag is "Color"));
        NavigationFixture.Named<TextBlock>(demo, "Color").Text.Should().Be("Crimson");
        await Save(demo, $"order-{cacheCapacity}");
        await NavigationFixture.Click(NavigationFixture.Named<Button>(demo, "Delete"));
        if (VisualTreeHelper.GetOpenPopupsForXamlRoot(demo.XamlRoot).FirstOrDefault()?.Child is { } overlay)
        {
            await Save(overlay, $"dialog-{(useOverlay ? "overlay" : "window")}");
        }

        await NavigationFixture.Close(window);

        var (secondWindow, secondDemo) = await Open(store, cacheCapacity);
        NavigationFixture.Named<TextBox>(secondDemo, "Note").Text.Should().Be("Fragile & heavy");
        NavigationFixture.Named<ListView>(secondDemo, "Lines").SelectedIndex.Should().Be(3);
        NavigationFixture.Named<TextBlock>(secondDemo, "Color").Text.Should().Be("Crimson");
        await Save(secondDemo, $"restored-{cacheCapacity}");
        secondDemo.Navigator.CurrentPage!.Dialogs.Should().HaveCount(1, "the dialog is part of the session");
        await NavigationFixture.Click(NavigationFixture.Named<Button>(secondDemo, "GoBack"));
        secondDemo.Navigator.CurrentPage!.Dialogs.Should().BeEmpty();
        await NavigationFixture.Click(NavigationFixture.Named<Button>(secondDemo, "GoBack"));
        NavigationFixture.Named<TextBox>(secondDemo, "Filter").Text.Should().Be("101");
        NavigationFixture.Named<Button>(secondDemo, "GoBack").IsEnabled.Should().BeFalse();
        NavigationFixture.Named<Button>(secondDemo, "GoForward").IsEnabled.Should().BeTrue();
        await NavigationFixture.Close(secondWindow);
    });

    [Test]
    public Task Demo_When_ItSlides_Then_BothPagesShouldBeOnTheirWay() => UI.Run(async () =>
    {
        var (window, demo) = await Open(new MemoryStore(), 10);
        NavigationFixture.Named<ComboBox>(demo, "TransitionSelector").SelectedIndex = 1;
        await UI.Idle();
        var host = demo.NavigationHost;
        ((Sundew.Xaml.Navigation.SlidePageTransition)host.PageTransition!).Duration = TimeSpan.FromSeconds(1);
        await demo.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1001));
        var sawBoth = false;
        for (var i = 0; i < 300 && host.Children.Count == 2; i++)
        {
            await Task.Delay(10);
            var positions = host.Children.Select(x => x.TransformToVisual(host).TransformPoint(default).X).ToArray();
            if (!sawBoth && positions.Length == 2 && positions[0] < -100 && positions[1] > 100)
            {
                sawBoth = true;
                Math.Abs(positions[1] - positions[0] - host.ActualWidth).Should().BeLessThan(2);
                await Save(demo, "slide");
            }
        }

        sawBoth.Should().BeTrue();
        host.Children.Single().TransformToVisual(host).TransformPoint(default).X.Should().Be(0);
        (host.Children.Single().RenderTransform is TranslateTransform).Should().BeFalse("a page that is not on its way has none");
        await NavigationFixture.Close(window);
    });

    private static async Task<(Window Window, NavigationDemo Demo)> Open(INavigationStore store, int cacheCapacity)
    {
        var demo = new NavigationDemo(store, cacheCapacity) { RequestedTheme = ElementTheme.Light };
        var window = new Window { Title = "Demo", Content = demo };
        window.AppWindow.Resize(new SizeInt32(900, 1100));
        await NavigationFixture.Open(window);
        await demo.Restoring;
        await UI.Idle();
        return (window, demo);
    }

    private static async Task Save(UIElement element, string name)
    {
        if (Environment.GetEnvironmentVariable("NAVIGATION_SCREENSHOTS") is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
            var bitmap = new RenderTargetBitmap();
            await bitmap.RenderAsync(element);
            var pixels = (await bitmap.GetPixelsAsync()).ToArray();

            // Width and height, then blue, green, red and alpha.
            using var file = new BinaryWriter(File.Create(Path.Combine(folder, name + ".bgra")));
            file.Write(bitmap.PixelWidth);
            file.Write(bitmap.PixelHeight);
            file.Write(pixels);
        }
    }
}
