// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageStackFixture.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tests;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Sundew.Xaml.Controls;
using Border = System.Windows.Controls.Border;

/// <summary>
/// A window hosting an 800 by 600 page stack of test pages, with helpers to let layout, the dispatcher and real time
/// run, and to send it the wheel and keys the way the input manager would.
/// </summary>
internal sealed class PageStackFixture : IDisposable
{
    public const double StackWidth = 800;
    public const double StackHeight = 600;

    public PageStackFixture(IEnumerable<TestPage> pages, bool animate = false, int radius = 2, double padding = 20, double spacing = 20, bool fill = false)
    {
        this.Pages = new ObservableCollection<TestPage>(pages);
        this.Stack = new PageStack
        {
            ItemsSource = this.Pages,
            ItemTemplate = new DataTemplate(typeof(TestPage)) { VisualTree = new FrameworkElementFactory(typeof(TestPageView)) },
            IsAnimationEnabled = animate,
            FillViewport = fill,
            RealizationRadius = radius,
            Padding = new Thickness(padding),
            Spacing = spacing,
            MaxPageWidth = 2000,
            Width = StackWidth,
            Height = StackHeight,
        };

        // A real window, so that the stack is loaded, has a presentation source for keys and gets frames to animate
        // with. Out of sight and never activated, so that it does not get in the way of whoever runs the tests.
        this.Window = new Window
        {
            Content = this.Stack,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -20000,
            Top = -20000,
        };
        this.Window.Show();
        this.Layout();
    }

    public ObservableCollection<TestPage> Pages { get; }

    public PageStack Stack { get; }

    public Window Window { get; }

    public PageSnapGeometry Geometry => this.Stack.Geometry ?? throw new InvalidOperationException("No layout yet.");

    /// <summary>
    /// Gets the offset the scroll viewer is actually at, which is what is on screen. The stack's own
    /// <see cref="PageStack.VerticalOffset"/> runs ahead of it while a change waits for layout, so outside an animation
    /// the two have to agree, or a change the stack asked for was never applied, or never seen to be.
    /// </summary>
    public double Offset
    {
        get
        {
            var shown = this.Stack.ScrollViewer.VerticalOffset;
            if (!this.Stack.IsScrollAnimating && Math.Abs(this.RequestedOffset - shown) > 0.5)
            {
                throw new InvalidOperationException($"The stack asked for {this.RequestedOffset}, but the scroll viewer is at {shown}.");
            }

            return shown;
        }
    }

    /// <summary>
    /// Gets the offset the stack reports, which is the one it last asked for while that waits for layout.
    /// </summary>
    public double RequestedOffset => this.Stack.VerticalOffset;

    public static IEnumerable<TestPage> Uniform(int count, double height) =>
        Enumerable.Range(0, count).Select(i => new TestPage(i, height));

    public static IEnumerable<T> Descendants<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var descendant in Descendants<T>(child))
            {
                yield return descendant;
            }
        }
    }

    /// <summary>
    /// Runs layout and the queued dispatcher work until things settle, without waiting for any time to pass.
    /// </summary>
    public void Layout()
    {
        for (var i = 0; i < 6; i++)
        {
            this.Window.UpdateLayout();
            DoEvents();
        }
    }

    /// <summary>
    /// Lets real time pass, so that timers fire and frames are drawn.
    /// </summary>
    /// <param name="milliseconds">How long.</param>
    public void Wait(int milliseconds)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(milliseconds);
        while (DateTime.UtcNow < deadline)
        {
            Pause(10);
            this.Layout();
        }
    }

    /// <summary>
    /// Lets real time pass until <paramref name="condition"/> holds.
    /// </summary>
    /// <param name="condition">The condition.</param>
    /// <param name="timeoutMilliseconds">How long to wait at most.</param>
    public void WaitUntil(Func<bool> condition, int timeoutMilliseconds = 3000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMilliseconds);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException("Condition not met in time.");
            }

            Pause(10);
            this.Layout();
        }
    }

    /// <summary>
    /// Turns the wheel over a point of the stack: the tunneling event first and, unless that was handled, the bubbling
    /// one, as the input manager does.
    /// </summary>
    /// <param name="notches">The notches; positive scrolls down.</param>
    /// <param name="at">Where, by default the middle of the stack.</param>
    public void Wheel(double notches, Point? at = null)
    {
        var target = this.Stack.InputHitTest(at ?? new Point(StackWidth / 2, StackHeight / 2)) ?? this.Stack;
        var delta = (int)Math.Round(-notches * Mouse.MouseWheelDeltaForOneLine);
        var timestamp = Environment.TickCount;
        var preview = new MouseWheelEventArgs(Mouse.PrimaryDevice, timestamp, delta) { RoutedEvent = UIElement.PreviewMouseWheelEvent };
        target.RaiseEvent(preview);
        if (!preview.Handled)
        {
            target.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, timestamp, delta) { RoutedEvent = UIElement.MouseWheelEvent });
        }
    }

    /// <summary>
    /// Presses a key with the stack, or an element in it, focused.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="target">The focused element, by default the stack.</param>
    public void Press(Key key, IInputElement? target = null)
    {
        target ??= this.Stack;
        var source = PresentationSource.FromVisual(this.Stack) ?? throw new InvalidOperationException("The stack is not shown.");
        var preview = new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        target.RaiseEvent(preview);
        if (!preview.Handled)
        {
            target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key) { RoutedEvent = Keyboard.KeyDownEvent });
        }
    }

    /// <summary>
    /// Gets the scroll viewer inside the page at <paramref name="index"/>.
    /// </summary>
    /// <param name="index">The page.</param>
    /// <returns>The scroll viewer.</returns>
    public ScrollViewer InnerOf(int index) =>
        Descendants<ScrollViewer>(this.Stack.ContainerFromIndex(index) ?? throw new InvalidOperationException("Not realized.")).First();

    public void Dispose()
    {
        this.Window.Close();
        Dispatcher.CurrentDispatcher.InvokeShutdown();
    }

    /// <summary>
    /// Gets the vertical scrollbar of a scroll viewer, and the body of its thumb, which is what is squashed.
    /// </summary>
    /// <param name="scroller">The scroll viewer.</param>
    /// <returns>The scrollbar and the thumb's body.</returns>
    public static (ScrollBar Bar, FrameworkElement ThumbBody) ScrollBarOf(ScrollViewer scroller)
    {
        var bar = (ScrollBar)scroller.Template.FindName("PART_VerticalScrollBar", scroller);
        var thumb = bar.Track.Thumb;
        return (bar, (FrameworkElement)VisualTreeHelper.GetChild(thumb, 0));
    }

    private static void DoEvents()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    private static void Pause(int milliseconds)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    /// <summary>
    /// The view of a test page, made from the page it is given as its data context.
    /// </summary>
    private sealed class TestPageView : Decorator
    {
        public TestPageView()
        {
            this.DataContextChanged += (_, e) => this.Child = e.NewValue is TestPage page ? Create(page) : null;
        }

        private static UIElement Create(TestPage page)
        {
            if (page.Inner is { } inner)
            {
                var content = new Canvas { Height = inner, Background = Brushes.Transparent };
                return new Border
                {
                    Tag = page.Index,
                    Child = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto },
                };
            }

            return new Border { Height = page.Height, Tag = page.Index, Child = new Canvas { Height = page.Height } };
        }
    }
}
