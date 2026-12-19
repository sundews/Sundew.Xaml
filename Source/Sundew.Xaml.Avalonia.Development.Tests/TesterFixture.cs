// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TesterFixture.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tests;

using System;
using System.Linq;
using System.Threading.Tasks;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Sundew.Xaml.Avalonia.Development.Tester;
using Sundew.Xaml.Interactions;

/// <summary>
/// The tester's view in a window, with the input a finger, a mouse and a keyboard give it.
/// </summary>
public sealed class TesterFixture : IDisposable
{
    private TesterFixture(Window window, InteractionsDemo view)
    {
        this.Window = window;
        this.View = view;
    }

    public Window Window { get; }

    public InteractionsDemo View { get; }

    public InteractionsDemoViewModel ViewModel => this.View.ViewModel;

    public static TesterFixture Show(double width = 1000, double height = 640, ContactRecognizerOptions? options = null)
    {
        var view = new InteractionsDemo();
        if (options != null)
        {
            Interactions.SetOptions(view, options);
        }

        var window = new Window { Width = width, Height = height, RequestedThemeVariant = ThemeVariant.Light, Content = view };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return new TesterFixture(window, view);
    }

    public static async Task Wait(TimeSpan time)
    {
        await Task.Delay(time);
        Dispatcher.UIThread.RunJobs();
    }

    public Border Card(int index) => this.Window.GetVisualDescendants().OfType<Border>().Where(x => x.Classes.Contains("card")).ElementAt(index);

    public Border Glyph(int index) => this.Window.GetVisualDescendants().OfType<Border>().Where(x => x.Classes.Contains("glyph")).ElementAt(index);

    public Grid LogLine(int index) => this.Window.GetVisualDescendants().OfType<Grid>().Where(x => x.Classes.Contains("log-entry")).ElementAt(index);

    public Button Favorite(int index) => this.Window.GetVisualDescendants().OfType<Button>().Where(x => x.Classes.Contains("favorite")).ElementAt(index);

    public T Named<T>(string name)
        where T : Control
        => this.Window.GetVisualDescendants().OfType<T>().Single(x => x.Name == name);

    public Point CenterOf(Visual visual) => visual.TranslatePoint(new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2), this.Window)!.Value;

    public IHeadlessTouchPointer TouchDown(Point point)
    {
        var pointer = this.Window.TouchBegin(point, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        return pointer;
    }

    public void TouchDrag(IHeadlessTouchPointer pointer, Point from, Vector by, int steps = 8)
    {
        for (var step = 1; step <= steps; step++)
        {
            this.Window.TouchMove(pointer, from + (by * step / steps), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
    }

    public void TouchUp(IHeadlessTouchPointer pointer, Point point)
    {
        this.Window.TouchEnd(pointer, point, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    public void Swipe(Point from, Vector by, int steps = 8)
    {
        var pointer = this.TouchDown(from);
        this.TouchDrag(pointer, from, by, steps);
        this.TouchUp(pointer, from + by);
    }

    public void Tap(Point point)
    {
        var pointer = this.TouchDown(point);
        this.TouchUp(pointer, point);
    }

    public async Task Hold(Point point, TimeSpan time)
    {
        var pointer = this.TouchDown(point);
        await Wait(time);
        this.TouchUp(pointer, point);
    }

    /// <summary>
    /// Draws popups into the window rather than into windows of their own, so that where they are can be measured.
    /// </summary>
    public void UseOverlayPopups()
    {
        this.Window.Styles.Add(new Style(x => x.OfType<Popup>()) { Setters = { new Setter(Popup.ShouldUseOverlayLayerProperty, true) } });
        this.Window.Styles.Add(new Style(x => x.Is<Control>()) { Setters = { new Setter(ToolTip.ShouldUseOverlayLayerProperty, true) } });
    }

    /// <summary>
    /// Gets where the open tooltip is in the window. Needs <see cref="UseOverlayPopups"/>.
    /// </summary>
    /// <returns>The bounds.</returns>
    public Rect ToolTipBounds()
    {
        var toolTip = this.Window.GetVisualDescendants().OfType<ToolTip>().Single(x => x.IsEffectivelyVisible);
        return new Rect(toolTip.TranslatePoint(default, this.Window)!.Value, toolTip.Bounds.Size);
    }

    public void Click(Point point)
    {
        this.Window.MouseMove(point, RawInputModifiers.None);
        this.Window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
        this.Window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    public void RightClick(Point point)
    {
        this.Window.MouseMove(point, RawInputModifiers.None);
        this.Window.MouseDown(point, MouseButton.Right, RawInputModifiers.None);
        this.Window.MouseUp(point, MouseButton.Right, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    public void Dispose()
    {
        this.Window.Close();
        Dispatcher.UIThread.RunJobs();
    }
}
