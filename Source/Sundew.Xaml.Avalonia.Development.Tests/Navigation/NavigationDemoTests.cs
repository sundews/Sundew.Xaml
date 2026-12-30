// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationDemoTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tests.Navigation;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Media.Imaging;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using TUnit.Core;
using Sundew.Navigation;
using Sundew.Xaml.Avalonia.Development.Tester.Navigation;
using Sundew.Xaml.Development.Navigation;
using Sundew.Xaml.Development.Tests.Navigation;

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
    public Task Demo_When_ItIsUsedAndClosedAndOpenedAgain_Then_ItShouldGoOnWhereItWas(int cacheCapacity, bool useOverlay) => Headless.Run(async () =>
    {
        var store = new MemoryStore();
        var (window, demo) = await Open(store, cacheCapacity);
        NavigationFixture.Named<ComboBox>(demo, "TransitionSelector").SelectedIndex = 2;
        NavigationFixture.Named<CheckBox>(demo, "UseOverlay").IsChecked = useOverlay;
        NavigationFixture.Named<TextBox>(demo, "Filter").Text = "101";
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Save(window, $"orders-{cacheCapacity}");
        NavigationFixture.Click(demo.GetVisualDescendants().OfType<Button>().First(x => x.Classes.Contains("order")));
        NavigationFixture.Named<TextBlock>(demo, "Title").Text.Should().Be("Order 1010");
        NavigationFixture.Named<TextBox>(demo, "Note").Text = "Fragile & heavy";
        NavigationFixture.Named<ListBox>(demo, "Lines").SelectedIndex = 3;
        NavigationFixture.Click(NavigationFixture.Named<Button>(demo, "PickColor"));
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        NavigationFixture.Click(demo.GetVisualDescendants().OfType<Button>().First(x => x.Classes.Contains("color")));
        NavigationFixture.Named<TextBlock>(demo, "Color").Text.Should().Be("Crimson");
        Save(window, $"order-{cacheCapacity}");
        NavigationFixture.Click(NavigationFixture.Named<Button>(demo, "Delete"));
        window.OwnedWindows.Count.Should().Be(useOverlay ? 0 : 1);
        Save(window.OwnedWindows.FirstOrDefault() ?? window, $"dialog-{(useOverlay ? "overlay" : "window")}");
        window.Close();
        Dispatcher.UIThread.RunJobs();

        var (secondWindow, secondDemo) = await Open(store, cacheCapacity);
        NavigationFixture.Named<TextBox>(secondDemo, "Note").Text.Should().Be("Fragile & heavy");
        NavigationFixture.Named<ListBox>(secondDemo, "Lines").SelectedIndex.Should().Be(3);
        NavigationFixture.Named<TextBlock>(secondDemo, "Color").Text.Should().Be("Crimson");
        secondWindow.OwnedWindows.Should().HaveCount(1, "the dialog is part of the session");
        NavigationFixture.Click(NavigationFixture.Named<Button>(secondDemo, "GoBack"));
        secondWindow.OwnedWindows.Should().BeEmpty();
        NavigationFixture.Click(NavigationFixture.Named<Button>(secondDemo, "GoBack"));
        NavigationFixture.Named<TextBox>(secondDemo, "Filter").Text.Should().Be("101");
        NavigationFixture.Named<Button>(secondDemo, "GoBack").IsEffectivelyEnabled.Should().BeFalse();
        NavigationFixture.Named<Button>(secondDemo, "GoForward").IsEffectivelyEnabled.Should().BeTrue();
        secondWindow.Close();
        Dispatcher.UIThread.RunJobs();
    });

    [Test]
    public Task Demo_When_ItSlides_Then_BothPagesShouldBeOnTheirWay() => Headless.Run(async () =>
    {
        var (window, demo) = await Open(new MemoryStore(), 10);
        NavigationFixture.Named<ComboBox>(demo, "TransitionSelector").SelectedIndex = 1;
        await demo.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1001));
        Dispatcher.UIThread.RunJobs();
        var sawBoth = false;
        for (var i = 0; i < 100; i++)
        {
            await Task.Delay(10);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            var pages = demo.NavigationHost.GetVisualDescendants().OfType<UserControl>().ToArray();
            if (pages.Length == 1)
            {
                break;
            }

            var positions = pages.Select(x => x.TranslatePoint(default, demo.NavigationHost)!.Value.X).ToArray();
            if (!sawBoth && positions[0] < -100 && positions[1] > 100)
            {
                sawBoth = true;
                Math.Abs(positions[1] - positions[0] - demo.NavigationHost.Bounds.Width).Should().BeLessThan(2);
                Save(window, "slide");
            }
        }

        sawBoth.Should().BeTrue();
        demo.NavigationHost.GetVisualDescendants().OfType<UserControl>().Single().TranslatePoint(default, demo.NavigationHost)!.Value.X.Should().Be(0);
        window.Close();
        Dispatcher.UIThread.RunJobs();
    });

    private static async Task<(Window Window, NavigationDemo Demo)> Open(INavigationStore store, int cacheCapacity)
    {
        var demo = new NavigationDemo(store, cacheCapacity);
        var window = new Window { Width = 560, Height = 720, RequestedThemeVariant = ThemeVariant.Light, Content = demo };
        window.Show();
        await demo.Restoring;
        Dispatcher.UIThread.RunJobs();
        return (window, demo);
    }

    private static void Save(TopLevel topLevel, string name)
    {
        if (Environment.GetEnvironmentVariable("NAVIGATION_SCREENSHOTS") is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
            topLevel.CaptureRenderedFrame()?.Save(Path.Combine(folder, name + ".png"), PngBitmapEncoderOptions.Default);
        }
    }
}
