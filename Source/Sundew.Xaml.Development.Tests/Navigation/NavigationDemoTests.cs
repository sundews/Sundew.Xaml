// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationDemoTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tests.Navigation;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AwesomeAssertions;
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
        Save(demo, $"orders-{cacheCapacity}");
        await NavigationFixture.Click(NavigationFixture.Descendants(demo).OfType<Button>().First(x => x.Tag is "Order"));
        NavigationFixture.Named<TextBlock>(demo, "Title").Text.Should().Be("Order 1010");
        NavigationFixture.Named<TextBox>(demo, "Note").Text = "Fragile & heavy";
        NavigationFixture.Named<ListBox>(demo, "Lines").SelectedIndex = 3;
        await NavigationFixture.Click(NavigationFixture.Named<Button>(demo, "PickColor"));
        Save(demo, $"color-{cacheCapacity}");
        await NavigationFixture.Click(NavigationFixture.Descendants(demo).OfType<Button>().First(x => x.Tag is "Color"));
        NavigationFixture.Named<TextBlock>(demo, "Color").Text.Should().Be("Crimson");
        Save(demo, $"order-{cacheCapacity}");
        await NavigationFixture.Click(NavigationFixture.Named<Button>(demo, "Delete"));
        Save(window.OwnedWindows.Cast<Window>().SingleOrDefault() ?? window, $"dialog-{(useOverlay ? "overlay" : "window")}");

        await NavigationFixture.Close(window);

        var (secondWindow, secondDemo) = await Open(store, cacheCapacity);
        NavigationFixture.Named<TextBox>(secondDemo, "Note").Text.Should().Be("Fragile & heavy");
        NavigationFixture.Named<ListBox>(secondDemo, "Lines").SelectedIndex.Should().Be(3);
        NavigationFixture.Named<TextBlock>(secondDemo, "Color").Text.Should().Be("Crimson");
        Save(secondDemo, $"restored-{cacheCapacity}");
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
        for (var i = 0; i < 300 && VisualTreeHelper.GetChildrenCount(host) == 2; i++)
        {
            await Task.Delay(10);
            var positions = GetPages(host).Select(x => x.TranslatePoint(default, host).X).ToArray();
            if (!sawBoth && positions.Length == 2 && positions[0] < -100 && positions[1] > 100)
            {
                sawBoth = true;
                Math.Abs(positions[1] - positions[0] - host.ActualWidth).Should().BeLessThan(2);
                Save(demo, "slide");
            }
        }

        sawBoth.Should().BeTrue();
        GetPages(host).Single().TranslatePoint(default, host).X.Should().Be(0);
        (GetPages(host).Single().RenderTransform is TranslateTransform).Should().BeFalse("a page that is not on its way has none");
        await NavigationFixture.Close(window);
    });

    private static UIElement[] GetPages(DependencyObject host)
    {
        return Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(host)).Select(x => (UIElement)VisualTreeHelper.GetChild(host, x)).ToArray();
    }

    private static async Task<(Window Window, NavigationDemo Demo)> Open(INavigationStore store, int cacheCapacity)
    {
        var demo = new NavigationDemo(store, cacheCapacity);
        var window = new Window { Title = "Demo", Content = demo, Width = 700, Height = 860, Left = -20000, ShowInTaskbar = false, ShowActivated = false };
        await NavigationFixture.Open(window);
        await demo.Restoring;
        await UI.Idle();
        return (window, demo);
    }

    private static void Save(FrameworkElement element, string name)
    {
        if (Environment.GetEnvironmentVariable("NAVIGATION_SCREENSHOTS") is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
            var bitmap = new RenderTargetBitmap((int)element.ActualWidth, (int)element.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(element);
            var encoder = new PngBitmapEncoder { Frames = { BitmapFrame.Create(bitmap) } };
            using var file = File.Create(Path.Combine(folder, name + ".png"));
            encoder.Save(file);
        }
    }
}
