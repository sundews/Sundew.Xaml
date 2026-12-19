// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Screenshots.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tests;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Shapes;
using global::Avalonia.Headless;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using TUnit.Core;
using Sundew.Xaml.Interactions;

/// <summary>
/// Renders the moments the article shows, with a marker where the finger is. Run on demand only:
/// <c>dotnet run --project Sundew.Xaml.Avalonia.Development.Tests -- --treenode-filter "/*/*/Screenshots/*"</c>.
/// </summary>
[NotInParallel]
public class Screenshots
{
    private static readonly string Folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Resources", "Interactions"));

    [Test]
    [Explicit]
    public Task Render() => Headless.Run(async () =>
    {
        Directory.CreateDirectory(Folder);

        // Desktop width: a swipe on its way, armed, the menu it opened, and the tooltip a hold shows.
        using (var fixture = TesterFixture.Show(1000, 620))
        {
            var marker = AddFingerMarker(fixture);
            var card = fixture.Card(1);
            var from = fixture.CenterOf(card) - new Vector(120, 0);
            var pointer = fixture.TouchDown(from);
            fixture.TouchDrag(pointer, from, new Vector(24, 0));
            Place(marker, from + new Vector(24, 0));
            Save(fixture, "swipe-peek.png");

            fixture.TouchDrag(pointer, from + new Vector(24, 0), new Vector(40, 2));
            Place(marker, from + new Vector(64, 2));
            Save(fixture, "swipe-armed.png");

            fixture.TouchUp(pointer, from + new Vector(64, 2));
            Save(fixture, "swipe-menu.png");
            card.ContextMenu!.Close();
            Hide(marker);

            var newButton = fixture.Named<Button>("NewButton");
            var at = fixture.CenterOf(newButton);
            pointer = fixture.TouchDown(at);
            Place(marker, at);
            await TesterFixture.Wait(TimeSpan.FromMilliseconds(700));
            Save(fixture, "hold-tooltip.png");
            fixture.TouchUp(pointer, at);
            Hide(marker);

            // A long swipe past the detent, not yet released: the row is armed to delete.
            var row = fixture.Card(2);
            var start = row.TranslatePoint(new Point(row.Bounds.Width - 60, row.Bounds.Height / 2), fixture.Window)!.Value;
            pointer = fixture.TouchDown(start);
            fixture.TouchDrag(pointer, start, new Vector(-175, 0));
            Place(marker, start - new Vector(175, 0));
            Save(fixture, "long-swipe-armed.png");
            fixture.TouchUp(pointer, start - new Vector(20, 0));
            Hide(marker);

            // A hold on the search box asks what it is for, rather than selecting a word.
            var search = fixture.Named<TextBox>("SearchBox");
            search.Text = "quarterly budget plan";
            at = fixture.CenterOf(search);
            pointer = fixture.TouchDown(at);
            Place(marker, at);
            await TesterFixture.Wait(TimeSpan.FromMilliseconds(700));
            Save(fixture, "text-box-hold-tooltip.png");
            fixture.TouchUp(pointer, at);
            Hide(marker);
            search.Text = string.Empty;

            // Selecting several: a tap on an icon starts it, and then each tap adds a file.
            fixture.Tap(fixture.CenterOf(fixture.Glyph(0)));
            fixture.Tap(fixture.CenterOf(fixture.Card(2)));
            at = fixture.CenterOf(fixture.Card(4));
            fixture.Tap(at);
            Place(marker, at);
            Save(fixture, "select-several.png");
            fixture.ViewModel.Selection.Clear();
            Hide(marker);
        }

        // The menu a text box opens when a selection handle is let go: where Avalonia places it, and where the unified mode does.
        foreach (var (mode, name) in new[] { (InteractionMode.Platform, "selection-menu-avalonia.png"), (InteractionMode.Unified, "selection-menu-placed.png") })
        {
            using var fixture = TesterFixture.Show(1000, 620);
            var marker = AddFingerMarker(fixture);
            Interactions.SetMode(fixture.View, mode);
            var search = fixture.Named<TextBox>("SearchBox");
            search.Text = "quarterly budget plan";
            var word = fixture.CenterOf(search) - new Vector((search.Bounds.Width / 2) - 40, 0);
            fixture.Tap(word);
            fixture.Tap(word);
            var end = fixture.Window.GetVisualDescendants().OfType<TextSelectionHandle>().Where(x => x.IsEffectivelyVisible)
                .OrderBy(x => x.TranslatePoint(default, fixture.Window)!.Value.X).Last();
            var grip = fixture.CenterOf(end);
            var pointer = fixture.TouchDown(grip);
            fixture.TouchDrag(pointer, grip, new Vector(60, 0));
            fixture.TouchUp(pointer, grip + new Vector(60, 0));
            Save(fixture, name);
            search.ContextFlyout!.Hide();
        }

        // Phone width: the same row menu and tooltip.
        using (var fixture = TesterFixture.Show(390, 780))
        {
            var marker = AddFingerMarker(fixture);
            var card = fixture.Card(2);
            var from = fixture.CenterOf(card) + new Vector(60, 0);
            fixture.Swipe(from, new Vector(-70, 0));
            Place(marker, from - new Vector(70, 0));
            Save(fixture, "phone-swipe-menu.png");
            card.ContextMenu!.Close();
            Hide(marker);

            var glyph = fixture.Glyph(0);
            var at = fixture.CenterOf(glyph);
            var pointer = fixture.TouchDown(at);
            Place(marker, at);
            await TesterFixture.Wait(TimeSpan.FromMilliseconds(700));
            Save(fixture, "phone-hold-tooltip.png");
            fixture.TouchUp(pointer, at);
        }

        // The mouse, for comparison: the same menu by a right click.
        using (var fixture = TesterFixture.Show(1000, 620))
        {
            fixture.RightClick(fixture.CenterOf(fixture.Card(1)));
            Save(fixture, "mouse-right-click.png");
            fixture.Card(1).ContextMenu!.Close();
        }
    });

    private static Ellipse AddFingerMarker(TesterFixture fixture)
    {
        // Popups are drawn into the window rather than into windows of their own, so that one frame holds them.
        fixture.Window.Styles.Add(new Style(x => x.OfType<Popup>()) { Setters = { new Setter(Popup.ShouldUseOverlayLayerProperty, true) } });
        fixture.Window.Styles.Add(new Style(x => x.Is<Control>()) { Setters = { new Setter(ToolTip.ShouldUseOverlayLayerProperty, true) } });
        var marker = new Ellipse
        {
            Width = 44,
            Height = 44,
            Fill = new SolidColorBrush(Color.FromArgb(70, 40, 40, 40)),
            Stroke = new SolidColorBrush(Color.FromArgb(160, 255, 255, 255)),
            StrokeThickness = 2,
            IsHitTestVisible = false,
            IsVisible = false,
        };
        var canvas = new Canvas { IsHitTestVisible = false, Children = { marker } };
        var view = fixture.View;
        fixture.Window.Content = null;
        fixture.Window.Content = new Panel { Children = { view, canvas } };
        Dispatcher.UIThread.RunJobs();
        return marker;
    }

    private static void Place(Ellipse marker, Point point)
    {
        Canvas.SetLeft(marker, point.X - (marker.Width / 2));
        Canvas.SetTop(marker, point.Y - (marker.Height / 2));
        marker.IsVisible = true;
        Dispatcher.UIThread.RunJobs();
    }

    private static void Hide(Ellipse marker)
    {
        marker.IsVisible = false;
        Dispatcher.UIThread.RunJobs();
    }

    private static void Save(TesterFixture fixture, string name)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        using var frame = fixture.Window.CaptureRenderedFrame();
        frame!.Save(System.IO.Path.Combine(Folder, name), global::Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
}
