// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageStackTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Wpf.Development.Tests;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using AwesomeAssertions;
using Sundew.Xaml.Controls;
using TUnit.Core;
using Border = System.Windows.Controls.Border;

/// <summary>
/// The page stack in an 800 by 600 window with padding and spacing 20: 400 high pages snap at 0, 420, 840 and so on,
/// each page's top less the 20 kept above it. With <see cref="PageStack.FillViewport"/> every page is 560 high and they
/// snap 580 apart.
/// </summary>
[NotInParallel]
public class PageStackTests
{
    private const double Tolerance = 0.5;
    private const double Pitch = 580;

    [Test]
    public void Construct_Then_TheFirstPageShouldBeActiveWithOnlyNearbyPagesRealized()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(30, 400));

            f.Stack.ActiveIndex.Should().Be(0);
            f.Offset.Should().BeApproximately(0, Tolerance);
            f.Stack.RealizedIndices.Should().Equal(0, 1, 2);
        });
    }

    [Test]
    public void Wheel_When_TurnedANotchAtATime_Then_EachNotchShouldMoveExactlyOnePage()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(30, 400));

            f.Wheel(1);
            f.Layout();
            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(420, Tolerance);
            f.Stack.ScrollViewer.VerticalOffset.Should().BeApproximately(420, Tolerance);

            f.Wheel(2);
            f.Layout();
            f.Stack.ActiveIndex.Should().Be(3);
            f.Offset.Should().BeApproximately(1260, Tolerance);

            f.Wheel(-1);
            f.Layout();
            f.Stack.ActiveIndex.Should().Be(2);
            f.Offset.Should().BeApproximately(840, Tolerance);
        });
    }

    [Test]
    public void Wheel_When_PageIsTallerThanTheViewport_Then_ItShouldBeScrolledThroughBeforeTheNextPage()
    {
        Sta.Run(() =>
        {
            // Page 1 is 1500 high: its zone runs from 420 to 440 + 1500 + 20 - 600 = 1360.
            using var f = new PageStackFixture([new TestPage(0, 400), new TestPage(1, 1500), new TestPage(2, 400), new TestPage(3, 400)]);
            var offsets = new List<double>();

            for (var i = 0; i < 9; i++)
            {
                f.Wheel(1);
                f.Layout();
                offsets.Add(Math.Round(f.Offset));
            }

            offsets.Should().Equal(420, 580, 740, 900, 1060, 1220, 1360, 1940, 2360);

            // Going back up shows the end of the tall page first.
            f.Wheel(-1);
            f.Layout();
            f.Wheel(-1);
            f.Layout();
            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(1360, Tolerance);
        });
    }

    [Test]
    public void Wheel_When_Animated_Then_TheOffsetShouldGlideToThePageWithoutGoingBack()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(10, 400), animate: true);
            var offsets = new List<double>();
            f.Stack.ScrollViewer.ScrollChanged += (_, e) =>
            {
                if (ReferenceEquals(e.OriginalSource, f.Stack.ScrollViewer))
                {
                    offsets.Add(f.Stack.ScrollViewer.VerticalOffset);
                }
            };

            f.Wheel(1);

            // The target page is active at once, while the offset glides there.
            f.Stack.ActiveIndex.Should().Be(1);
            f.Stack.IsScrollAnimating.Should().BeTrue();

            f.WaitUntil(() => !f.Stack.IsScrollAnimating);
            f.Layout();

            f.Offset.Should().BeApproximately(420, Tolerance);
            f.Stack.ScrollViewer.VerticalOffset.Should().BeApproximately(420, Tolerance);
            offsets.Count.Should().BeGreaterThan(2, "the offset should have been animated over several frames");
            offsets.Should().BeInAscendingOrder();
            offsets.Should().OnlyContain(offset => offset >= -Tolerance && offset <= 420 + Tolerance);
        });
    }

    [Test]
    public void ActiveIndex_When_Set_Then_TheStackShouldScrollToThatPage()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(30, 400));

            f.Stack.ActiveIndex = 7;
            f.Layout();

            f.Offset.Should().BeApproximately(7 * 420, Tolerance);
            f.Stack.ScrollViewer.VerticalOffset.Should().BeApproximately(7 * 420, Tolerance);
            f.Stack.RealizedIndices.Should().Contain(7);
        });
    }

    [Test]
    public void ActiveIndex_When_Bound_Then_ScrollingShouldUpdateTheSourceAndTheSourceShouldScroll()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(30, 400));
            var model = new IndexModel();
            f.Stack.SetBinding(PageStack.ActiveIndexProperty, new Binding(nameof(IndexModel.Index)) { Source = model });

            f.Wheel(1);
            f.Layout();
            model.Index.Should().Be(1);

            model.Index = 5;
            f.Layout();
            f.Stack.ActiveIndex.Should().Be(5);
            f.Offset.Should().BeApproximately(5 * 420, Tolerance);

            f.Wheel(-1);
            f.Layout();
            model.Index.Should().Be(4);
            BindingOperations.GetBindingExpression(f.Stack, PageStack.ActiveIndexProperty).Should().NotBeNull();
        });
    }

    [Test]
    public void Press_When_PageDownEndPageUpAndHome_Then_TheStackShouldNavigate()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(12, 400));

            f.Press(Key.PageDown);
            f.Layout();
            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(420, Tolerance);

            f.Press(Key.End);
            f.Layout();
            f.Stack.ActiveIndex.Should().Be(11);
            f.Offset.Should().BeApproximately(11 * 420, Tolerance);

            f.Press(Key.PageUp);
            f.Layout();
            f.Stack.ActiveIndex.Should().Be(10);

            f.Press(Key.Home);
            f.Layout();
            f.Stack.ActiveIndex.Should().Be(0);
            f.Offset.Should().BeApproximately(0, Tolerance);
        });
    }

    [Test]
    public void Press_When_ATextBoxInAPageHasFocus_Then_ArrowKeysShouldBeLeftToIt()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(12, 400));
            var textBox = new TextBox();
            PageStackFixture.Descendants<Decorator>(f.Stack.ContainerFromIndex(0)!).First().Child = textBox;
            f.Layout();

            f.Press(Key.Down, textBox);
            f.Layout();
            f.Stack.ActiveIndex.Should().Be(0);

            f.Press(Key.PageDown, textBox);
            f.Layout();
            f.Stack.ActiveIndex.Should().Be(1);
        });
    }

    [Test]
    public void ScrollToPage_When_FarAway_Then_OnlyPagesWithinTheRadiusShouldBeRealized()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(30, 400));
            var unrealized = new List<int>();
            var realized = new List<int>();
            f.Stack.PageUnrealized += (_, e) => unrealized.Add(e.Index);
            f.Stack.PageRealized += (_, e) => realized.Add(e.Index);

            f.Stack.ScrollToPage(15, animate: false);
            f.Layout();

            f.Stack.ActiveIndex.Should().Be(15);
            f.Offset.Should().BeApproximately(15 * 420, Tolerance);
            f.Stack.RealizedIndices.Should().Equal(13, 14, 15, 16, 17);
            unrealized.OrderBy(i => i).Should().Equal(0, 1, 2);
            realized.OrderBy(i => i).Should().Equal(13, 14, 15, 16, 17);
            var panel = (Panel)f.Stack.ScrollViewer.Content;
            panel.Children.Cast<UIElement>().Should().Equal(f.Stack.RealizedIndices.Select(i => (UIElement)f.Stack.ContainerFromIndex(i)!));
        });
    }

    [Test]
    public void ScrollToPage_When_PagesAreKept_Then_PagesShouldKeepTheirContainersAfterScrollingAway()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(30, 400));
            f.Stack.KeepPagesRealized = true;
            var first = f.Stack.ContainerFromIndex(0);
            var unrealized = new List<int>();
            f.Stack.PageUnrealized += (_, e) => unrealized.Add(e.Index);

            f.Stack.ScrollToPage(15, animate: false);
            f.Layout();
            f.Stack.ScrollToPage(0, animate: false);
            f.Layout();

            unrealized.Should().BeEmpty();
            f.Stack.RealizedIndices.Should().Equal(0, 1, 2, 13, 14, 15, 16, 17);
            f.Stack.ContainerFromIndex(0).Should().BeSameAs(first);
            var panel = (Panel)f.Stack.ScrollViewer.Content;
            panel.Children.Cast<UIElement>().Should().Equal(f.Stack.RealizedIndices.Select(i => (UIElement)f.Stack.ContainerFromIndex(i)!));
        });
    }

    [Test]
    public void ScrollToPage_When_APageRealizedHandlerMovesTheStack_Then_ThePagesAroundTheNewActivePageShouldStayRealized()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(30, 400));
            f.Stack.KeepPagesRealized = true;
            var unrealized = new List<int>();
            var moved = false;
            f.Stack.PageUnrealized += (_, e) => unrealized.Add(e.Index);
            f.Stack.PageRealized += (_, e) =>
            {
                if (e.Index == 8 && !moved)
                {
                    moved = true;
                    f.Stack.ActiveIndex = 20;
                }
            };

            f.Stack.ScrollToPage(10, animate: false);
            f.Layout();

            moved.Should().BeTrue();
            unrealized.Should().BeEmpty();
            f.Stack.ActiveIndex.Should().Be(20);
            f.Stack.RealizedIndices.Should().Contain([18, 19, 20, 21, 22]);
        });
    }

    [Test]
    public void KeepPagesRealized_When_TurnedOff_Then_PagesOutOfReachShouldLoseTheirContainers()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(30, 400));
            f.Stack.KeepPagesRealized = true;
            f.Stack.ScrollToPage(15, animate: false);
            f.Layout();

            f.Stack.KeepPagesRealized = false;
            f.Layout();

            f.Stack.RealizedIndices.Should().Equal(13, 14, 15, 16, 17);
        });
    }

    [Test]
    public void RealizationRadius_When_IntMaxValue_Then_EveryPageShouldBeRealized()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(30, 400), radius: int.MaxValue);

            f.Stack.ScrollToPage(15, animate: false);
            f.Layout();

            f.Stack.RealizedIndices.Should().Equal(Enumerable.Range(0, 30));
        });
    }

    [Test]
    public void ScrollToVerticalOffset_When_TheUserLeavesTheStackBetweenPages_Then_ItShouldSettleOnTheNearestPage()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(30, 400));

            // Like dragging the scrollbar: the offset changes without going through the stack.
            f.Stack.ScrollViewer.ScrollToVerticalOffset(1000);
            f.Layout();
            f.Offset.Should().BeApproximately(1000, Tolerance);

            f.WaitUntil(() => Math.Abs(f.Offset - 840) < Tolerance);
            f.Stack.ActiveIndex.Should().Be(2);
        });
    }

    [Test]
    public void DragCompleted_When_TheThumbWasLeftBetweenPages_Then_TheStackShouldSnapToTheNearestPageAtOnce()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(30, 400));
            var (_, thumbBody) = PageStackFixture.ScrollBarOf(f.Stack.ScrollViewer);
            var thumb = (Thumb)VisualTreeHelper.GetParent(thumbBody);

            thumb.RaiseEvent(new DragStartedEventArgs(0, 0));
            f.Stack.ScrollViewer.ScrollToVerticalOffset(1000);
            f.Layout();
            f.Offset.Should().BeApproximately(1000, Tolerance);
            thumb.RaiseEvent(new DragCompletedEventArgs(0, 0, false));
            f.Layout();

            f.Offset.Should().BeApproximately(840, Tolerance);
            f.Stack.ActiveIndex.Should().Be(2);
        });
    }

    [Test]
    public void BringIntoView_When_ThePageIsBelowTheViewport_Then_TheStackShouldScrollToThatPage()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(6, 400));

            f.Stack.ContainerFromIndex(1)!.BringIntoView();
            f.Layout();

            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(420, Tolerance);
        });
    }

    [Test]
    public void BringIntoView_When_TheElementIsDeepInAListOfTheNextPage_Then_TheListAndTheStackShouldScrollToIt()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(InnerListPages(), fill: true);
            var inner = f.InnerOf(1);
            var field = new Border { Width = 200, Height = 30 };
            Canvas.SetTop(field, 1500);
            ((Canvas)inner.Content).Children.Add(field);
            f.Layout();

            field.BringIntoView();
            f.Layout();

            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(Pitch, Tolerance);
            inner.VerticalOffset.Should().BeGreaterThan(900);
        });
    }

    [Test]
    public void Unloaded_When_AnAnimationIsRunning_Then_TheStackShouldStillEndOnAPage()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(10, 400), animate: true);
            f.Wheel(1);
            f.Stack.IsScrollAnimating.Should().BeTrue();

            f.Window.Content = null;
            f.Layout();
            f.Window.Content = f.Stack;
            f.Layout();

            f.Stack.IsScrollAnimating.Should().BeFalse();
            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(420, Tolerance);
            f.Stack.ScrollViewer.VerticalOffset.Should().BeApproximately(420, Tolerance);
        });
    }

    [Test]
    public void Insert_When_APageIsInsertedAbove_Then_TheSamePageShouldStayInView()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(10, 400));
            f.Stack.ScrollToPage(5, animate: false);
            f.Layout();
            var container = f.Stack.ContainerFromIndex(5);

            f.Pages.Insert(0, new TestPage(100, 400));
            f.Layout();

            f.Stack.ActiveIndex.Should().Be(6);
            f.Offset.Should().BeApproximately(f.Geometry.StartOf(6), Tolerance);
            f.Stack.ScrollViewer.VerticalOffset.Should().BeApproximately(f.Geometry.StartOf(6), Tolerance);
            f.Stack.ContainerFromIndex(6).Should().BeSameAs(container);
            ((TestPage)((ContentControl)container!).Content).Index.Should().Be(5);
        });
    }

    [Test]
    public void Insert_When_APageIsInsertedAboveTheLastPage_Then_TheLastPageShouldStayInView()
    {
        Sta.Run(() =>
        {
            // The new offset is past the end the scroll viewer knew of before the insert.
            using var f = new PageStackFixture(PageStackFixture.Uniform(10, 400));
            f.Stack.ScrollToPage(9, animate: false);
            f.Layout();

            f.Pages.Insert(0, new TestPage(100, 400));
            f.Layout();

            f.Stack.ActiveIndex.Should().Be(10);
            f.Offset.Should().BeApproximately(10 * 420, Tolerance);
            f.Stack.ScrollViewer.VerticalOffset.Should().BeApproximately(10 * 420, Tolerance);
        });
    }

    [Test]
    public void Height_When_TheStackGrowsOnOneOfTheLastPages_Then_ThatPageShouldStaySnapped()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(10, 400));
            f.Stack.ScrollToPage(9, animate: false);
            f.Layout();

            f.Stack.Height = 1000;
            f.Layout();

            f.Stack.ActiveIndex.Should().Be(9);
            f.Offset.Should().BeApproximately(9 * 420, Tolerance);
            f.Stack.ScrollViewer.VerticalOffset.Should().BeApproximately(9 * 420, Tolerance);
        });
    }

    [Test]
    [Arguments(0, 1)]
    [Arguments(1, 1)]
    [Arguments(2, -1)]
    [Arguments(3, -1)]
    public void Execute_When_AnArrowOrTheTrackOfTheScrollbarIsClicked_Then_TheStackShouldMoveOnePage(int part, int direction)
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(10, 400));
            f.Stack.ScrollToPage(4, animate: false);
            f.Layout();
            RoutedCommand[] commands = [ScrollBar.LineDownCommand, ScrollBar.PageDownCommand, ScrollBar.LineUpCommand, ScrollBar.PageUpCommand];
            var command = commands[part];
            var (bar, _) = PageStackFixture.ScrollBarOf(f.Stack.ScrollViewer);
            var button = PageStackFixture.Descendants<RepeatButton>(bar).First(b => b.Command == command);

            command.Execute(null, button);
            f.Layout();

            f.Stack.ActiveIndex.Should().Be(4 + direction);
            f.Offset.Should().BeApproximately((4 + direction) * 420, Tolerance);
        });
    }

    [Test]
    public void Wheel_When_AListInAPageIsAtItsEndAndChains_Then_TheNextPageShouldBeShown()
    {
        Sta.Run(() =>
        {
            using var f = AtEndOfInnerList(animate: false, chaining: true);
            var reached = 0;
            f.Stack.ScrollLimitReached += (_, _) => reached++;

            f.Wheel(1);
            f.Layout();

            reached.Should().Be(0);
            f.Stack.ActiveIndex.Should().Be(2);
            f.Offset.Should().BeApproximately(2 * Pitch, Tolerance);
        });
    }

    [Test]
    public void Wheel_When_AListInAPageCanScroll_Then_TheListShouldScrollAndNotTheStack()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(InnerListPages(), fill: true);
            f.Stack.ScrollToPage(1, animate: false);
            f.Layout();
            var inner = f.InnerOf(1);

            f.Wheel(1);
            f.Layout();

            inner.VerticalOffset.Should().BeGreaterThan(0);
            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(Pitch, Tolerance);
        });
    }

    [Test]
    public void Wheel_When_AListInAPageIsAtItsEndAndDoesNotChain_Then_NothingShouldMove()
    {
        Sta.Run(() =>
        {
            using var f = AtEndOfInnerList(animate: false, chaining: false);
            var inner = f.InnerOf(1);
            var end = inner.ScrollableHeight;

            f.Wheel(1);
            f.Layout();

            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(Pitch, Tolerance);
            inner.VerticalOffset.Should().BeApproximately(end, Tolerance);

            // Over the margin above the page, outside the list, the wheel still changes pages.
            f.Wheel(1, new Point(400, 10));
            f.Layout();
            f.Stack.ActiveIndex.Should().Be(2);
        });
    }

    [Test]
    public void Wheel_When_AScrollViewerInAPageOptsOutOfChaining_Then_NothingShouldMoveAtItsEnd()
    {
        Sta.Run(() =>
        {
            using var f = AtEndOfInnerList(animate: false, chaining: true);
            PageStack.SetIsScrollChainingEnabled(f.InnerOf(1), false);

            f.Wheel(1);
            f.Layout();

            f.Stack.IsNestedScrollChainingEnabled.Should().BeTrue();
            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(Pitch, Tolerance);
        });
    }

    [Test]
    public void Wheel_When_OverTheTextOfARichTextBoxThatCanScroll_Then_TheRichTextBoxShouldScrollAndNotTheStack()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(6, 400));
            f.Stack.ScrollToPage(1, animate: false);
            f.Layout();
            var (richTextBox, overText) = AddRichTextBox(f, 1);

            f.Wheel(1, overText);
            f.Layout();

            richTextBox.VerticalOffset.Should().BeGreaterThan(0);
            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(420, Tolerance);
        });
    }

    [Test]
    public void Wheel_When_OverTheTextOfARichTextBoxAtItsEndThatDoesNotChain_Then_ItsScrollViewerShouldReachTheLimit()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(6, 400));
            f.Stack.IsNestedScrollChainingEnabled = false;
            f.Stack.ScrollToPage(1, animate: false);
            f.Layout();
            var (richTextBox, overText) = AddRichTextBox(f, 1);
            richTextBox.ScrollToEnd();
            f.Layout();
            var end = richTextBox.VerticalOffset;
            end.Should().BeGreaterThan(0);
            var reached = new List<ScrollLimitReachedEventArgs>();
            f.Stack.ScrollLimitReached += (_, e) => reached.Add(e);

            f.Wheel(1, overText);
            f.Layout();

            reached.Should().ContainSingle().Which.Scroller.Should().BeSameAs(richTextBox.Template.FindName("PART_ContentHost", richTextBox));
            reached[0].Direction.Should().Be(1);
            richTextBox.VerticalOffset.Should().BeApproximately(end, Tolerance);
            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(420, Tolerance);
        });
    }

    [Test]
    public void Wheel_When_PushingPastTheEndOfAListThatDoesNotChain_Then_TheLimitShouldBeReachedAndTheThumbSquashed()
    {
        Sta.Run(() =>
        {
            using var f = AtEndOfInnerList(animate: true, chaining: false);
            var inner = f.InnerOf(1);
            var end = inner.ScrollableHeight;
            var reached = new List<ScrollLimitReachedEventArgs>();
            f.Stack.ScrollLimitReached += (_, e) => reached.Add(e);

            f.Wheel(1);

            var (bar, thumbBody) = PageStackFixture.ScrollBarOf(inner);
            reached.Should().ContainSingle();
            reached[0].Scroller.Should().BeSameAs(inner);
            reached[0].Direction.Should().Be(1);
            var squash = thumbBody.RenderTransform.Should().BeOfType<ScaleTransform>().Subject;
            squash.ScaleY.Should().BeInRange(0.5, 0.999);

            // Squashed against the bottom, where the list ended, with the glow at the bottom of the list's scrollbar,
            // and the content has not moved.
            thumbBody.RenderTransformOrigin.Y.Should().Be(1);
            var glow = GlowBounds(f.Stack);
            glow.IsEmpty.Should().BeFalse();
            glow.Bottom.Should().BeApproximately(bar.TransformToAncestor(f.Stack).Transform(new Point(0, bar.ActualHeight)).Y, 1);
            f.Layout();
            inner.VerticalOffset.Should().BeApproximately(end, Tolerance);
            f.Offset.Should().BeApproximately(Pitch, Tolerance);
        });
    }

    [Test]
    public void Wheel_When_PushingRepeatedly_Then_TheThumbShouldBeSquashedHarderUpToACap()
    {
        Sta.Run(() =>
        {
            using var f = AtEndOfInnerList(animate: true, chaining: false);
            var (_, thumbBody) = PageStackFixture.ScrollBarOf(f.InnerOf(1));

            f.Wheel(1);
            var first = ((ScaleTransform)thumbBody.RenderTransform).ScaleY;
            f.Wheel(1);
            var second = ((ScaleTransform)thumbBody.RenderTransform).ScaleY;
            f.Wheel(1);
            var third = ((ScaleTransform)thumbBody.RenderTransform).ScaleY;
            f.Wheel(1);
            var fourth = ((ScaleTransform)thumbBody.RenderTransform).ScaleY;

            // Two pushes in quick succession reach full strength, and more pushes do not go past it: not on the thumb,
            // and not in the glow, whose edge is 230 opaque at full strength.
            var full = ScrollLimitPulse.ThumbScale(1, thumbBody.ActualHeight);
            first.Should().BeLessThan(1);
            second.Should().BeLessThan(first);
            third.Should().BeApproximately(full, 1e-6);
            fourth.Should().BeApproximately(full, 1e-6);
            GlowEdgeAlpha(f.Stack).Should().Be(230);
        });
    }

    [Test]
    public void Wheel_When_ScrollingTheOtherWayAfterAPush_Then_TheThumbShouldBeGivenBackAtOnce()
    {
        Sta.Run(() =>
        {
            using var f = AtEndOfInnerList(animate: true, chaining: false);
            var inner = f.InnerOf(1);
            var (_, thumbBody) = PageStackFixture.ScrollBarOf(inner);

            // A transform of its own, which has to come back as it was.
            var own = new TranslateTransform();
            thumbBody.RenderTransform = own;

            f.Wheel(1);
            thumbBody.RenderTransform.Should().NotBeSameAs(own);

            f.Wheel(-1);

            thumbBody.RenderTransform.Should().BeSameAs(own);
            thumbBody.ReadLocalValue(UIElement.RenderTransformOriginProperty).Should().BeSameAs(DependencyProperty.UnsetValue);
            GlowBounds(f.Stack).IsEmpty.Should().BeTrue();
            f.Layout();
            inner.VerticalOffset.Should().BeLessThan(inner.ScrollableHeight);
        });
    }

    [Test]
    public void Wheel_When_PushingAtTheTopOfAList_Then_TheThumbShouldBeSquashedAgainstTheTop()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(InnerListPages(), animate: true, fill: true);
            f.Stack.IsNestedScrollChainingEnabled = false;
            f.Stack.ScrollToPage(1, animate: false);
            f.Layout();
            var inner = f.InnerOf(1);
            var reached = new List<ScrollLimitReachedEventArgs>();
            f.Stack.ScrollLimitReached += (_, e) => reached.Add(e);

            f.Wheel(-1);

            var (_, thumbBody) = PageStackFixture.ScrollBarOf(inner);
            reached.Should().ContainSingle().Which.Direction.Should().Be(-1);
            thumbBody.RenderTransformOrigin.Y.Should().Be(0);
            f.Stack.ActiveIndex.Should().Be(1);
        });
    }

    [Test]
    public void Wheel_When_TheFeedbackHasFaded_Then_TheThumbShouldBeGivenBack()
    {
        Sta.Run(() =>
        {
            using var f = AtEndOfInnerList(animate: true, chaining: false);
            var (_, thumbBody) = PageStackFixture.ScrollBarOf(f.InnerOf(1));

            f.Wheel(1);
            thumbBody.RenderTransform.Should().BeOfType<ScaleTransform>();

            f.WaitUntil(() => thumbBody.ReadLocalValue(UIElement.RenderTransformProperty) == DependencyProperty.UnsetValue, 2000);
            GlowBounds(f.Stack).IsEmpty.Should().BeTrue();
        });
    }

    [Test]
    public void Wheel_When_ThereIsNoFeedback_Then_TheEventShouldStillBeRaisedButTheScrollbarLeftAlone()
    {
        Sta.Run(() =>
        {
            using var f = AtEndOfInnerList(animate: true, chaining: false);
            f.Stack.ScrollLimitFeedback = ScrollLimitFeedback.None;
            var (_, thumbBody) = PageStackFixture.ScrollBarOf(f.InnerOf(1));
            var reached = 0;
            f.Stack.ScrollLimitReached += (_, _) => reached++;

            f.Wheel(1);

            reached.Should().Be(1);
            thumbBody.ReadLocalValue(UIElement.RenderTransformProperty).Should().BeSameAs(DependencyProperty.UnsetValue);
            GlowBounds(f.Stack).IsEmpty.Should().BeTrue();
            f.Stack.ActiveIndex.Should().Be(1);
        });
    }

    [Test]
    public void Wheel_When_AnimationIsOff_Then_TheGlowShouldShowButTheThumbShouldNotBeSquashed()
    {
        Sta.Run(() =>
        {
            using var f = AtEndOfInnerList(animate: false, chaining: false);
            var (_, thumbBody) = PageStackFixture.ScrollBarOf(f.InnerOf(1));

            f.Wheel(1);

            thumbBody.ReadLocalValue(UIElement.RenderTransformProperty).Should().BeSameAs(DependencyProperty.UnsetValue);
            GlowBounds(f.Stack).IsEmpty.Should().BeFalse();
        });
    }

    [Test]
    public void Wheel_When_AControlInAPageUsesItWithoutAScrollViewer_Then_TheControlShouldKeepItAndTheStackStay()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(6, 400));
            f.Stack.ScrollToPage(1, animate: false);
            f.Layout();
            var spinner = new WheelSpinner { Width = 200, Height = 100, Background = Brushes.Transparent };
            var page = PageStackFixture.Descendants<Border>(f.Stack.ContainerFromIndex(1)!).First(border => border.Tag is int);
            page.Child = spinner;
            f.Layout();
            var overSpinner = spinner.TransformToAncestor(f.Stack).Transform(new Point(100, 50));

            f.Wheel(1, overSpinner);
            f.Layout();

            spinner.Turns.Should().Be(1);
            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(420, Tolerance);

            // A control that sees the wheel but leaves it unhandled does not keep the stack from moving.
            spinner.HandlesWheel = false;
            f.Wheel(1, overSpinner);
            f.Layout();

            spinner.Turns.Should().Be(2);
            f.Stack.ActiveIndex.Should().Be(2);
            f.Offset.Should().BeApproximately(2 * 420, Tolerance);
        });
    }

    [Test]
    public void Wheel_When_AControlInAPageUsesItAroundATextBox_Then_TheControlShouldKeepItOverTheText()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(6, 400));
            f.Stack.ScrollToPage(1, animate: false);
            f.Layout();
            var textBox = new TextBox { Text = "42" };
            var spinner = new WheelSpinner { Width = 200, Height = 100, Background = Brushes.Transparent, Child = textBox };
            var page = PageStackFixture.Descendants<Border>(f.Stack.ContainerFromIndex(1)!).First(border => border.Tag is int);
            page.Child = spinner;
            f.Layout();
            var overText = textBox.TransformToAncestor(f.Stack).Transform(new Point(5, textBox.ActualHeight / 2));
            PageStackFixture.Descendants<ScrollViewer>(textBox).Should().NotBeEmpty("the text box's scroll viewer, with nothing to scroll, is what is in the way");

            f.Wheel(1, overText);
            f.Layout();

            spinner.Turns.Should().Be(1);
            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(420, Tolerance);
        });
    }

    [Test]
    public void Wheel_When_AControlInAPageIsInAScrollViewerWithNothingToScroll_Then_OnlyTheControlUsingItShouldKeepTheStackStill()
    {
        Sta.Run(() =>
        {
            using var f = new PageStackFixture(PageStackFixture.Uniform(6, 400));
            f.Stack.ScrollToPage(1, animate: false);
            f.Layout();
            var spinner = new WheelSpinner { Width = 200, Height = 100, Background = Brushes.Transparent };
            var scrollViewer = new ScrollViewer { Content = spinner };
            var page = PageStackFixture.Descendants<Border>(f.Stack.ContainerFromIndex(1)!).First(border => border.Tag is int);
            page.Child = scrollViewer;
            f.Layout();
            scrollViewer.ScrollableHeight.Should().Be(0);
            var overSpinner = spinner.TransformToAncestor(f.Stack).Transform(new Point(100, 50));

            f.Wheel(1, overSpinner);
            f.Layout();

            spinner.Turns.Should().Be(1);
            f.Stack.ActiveIndex.Should().Be(1);
            f.Offset.Should().BeApproximately(420, Tolerance);

            // The scroll viewer marks the wheel handled although it has nothing to scroll: that must not keep the stack.
            spinner.HandlesWheel = false;
            f.Wheel(1, overSpinner);
            f.Layout();

            spinner.Turns.Should().Be(2);
            f.Stack.ActiveIndex.Should().Be(2);
            f.Offset.Should().BeApproximately(2 * 420, Tolerance);
        });
    }

    [Test]
    public void Measure_When_HeightIsUnbounded_Then_TheStackShouldBeAsTallAsItsPages()
    {
        Sta.Run(() =>
        {
            var view = new FrameworkElementFactory(typeof(Canvas));
            view.SetValue(FrameworkElement.HeightProperty, 400d);
            var stack = new PageStack
            {
                ItemsSource = PageStackFixture.Uniform(5, 400).ToList(),
                ItemTemplate = new DataTemplate(typeof(TestPage)) { VisualTree = view },
                Padding = new Thickness(20),
                Spacing = 20,
                RealizationRadius = 10,
                MaxPageWidth = 2000,
            };
            var panel = new StackPanel { Children = { stack } };

            for (var i = 0; i < 4; i++)
            {
                panel.Measure(new Size(800, double.PositiveInfinity));
                panel.Arrange(new Rect(panel.DesiredSize));
                panel.UpdateLayout();
            }

            stack.ActualHeight.Should().BeApproximately(20 + (5 * 400) + (4 * 20) + 20, Tolerance);
        });
    }

    /// <summary>
    /// Puts a 300 high rich text box with much more text than fits at the top of the page at <paramref name="index"/>,
    /// and finds a point over its text, where the mouse reports the document rather than a visual as the source.
    /// </summary>
    private static (RichTextBox RichTextBox, Point OverText) AddRichTextBox(PageStackFixture f, int index)
    {
        var document = new FlowDocument();
        for (var i = 0; i < 60; i++)
        {
            document.Blocks.Add(new Paragraph(new Run($"Paragraph {i} with some text in it.")));
        }

        var richTextBox = new RichTextBox { Document = document, Height = 300, VerticalAlignment = VerticalAlignment.Top };
        var page = PageStackFixture.Descendants<Border>(f.Stack.ContainerFromIndex(index)!).First(border => border.Tag is int);
        page.Child = richTextBox;
        f.Layout();

        var overText = richTextBox.TransformToAncestor(f.Stack).Transform(new Point(30, 20));
        f.Stack.InputHitTest(overText).Should().BeAssignableTo<ContentElement>("the wheel should come from the document, as it does over its text");
        richTextBox.ExtentHeight.Should().BeGreaterThan(richTextBox.ViewportHeight);
        return (richTextBox, overText);
    }

    private static IEnumerable<TestPage> InnerListPages() =>
        Enumerable.Range(0, 5).Select(i => new TestPage(i, 300, Inner: i == 1 ? 2000 : null));

    private static PageStackFixture AtEndOfInnerList(bool animate, bool chaining)
    {
        var f = new PageStackFixture(InnerListPages(), animate: animate, fill: true);
        f.Stack.IsNestedScrollChainingEnabled = chaining;
        f.Stack.ScrollToPage(1, animate: false);
        f.Layout();
        var inner = f.InnerOf(1);
        inner.ScrollToEnd();
        f.Layout();
        inner.VerticalOffset.Should().BeApproximately(inner.ScrollableHeight, Tolerance);
        inner.ScrollableHeight.Should().BeGreaterThan(0);
        return f;
    }

    /// <summary>
    /// Gets the bounds of the scroll limit glow, from what the stack's overlay draws, in the stack's coordinates.
    /// </summary>
    private static Rect GlowBounds(PageStack stack)
    {
        var overlay = (Visual)VisualTreeHelper.GetChild(stack, 1);
        return VisualTreeHelper.GetDrawing(overlay)?.Bounds ?? Rect.Empty;
    }

    /// <summary>
    /// Gets the alpha of the glow where it is strongest, at the end that was pushed against.
    /// </summary>
    private static byte GlowEdgeAlpha(PageStack stack)
    {
        var overlay = (Visual)VisualTreeHelper.GetChild(stack, 1);
        var brush = GeometryDrawings(VisualTreeHelper.GetDrawing(overlay)).Select(drawing => drawing.Brush).OfType<LinearGradientBrush>().Single();
        return brush.GradientStops[0].Color.A;
    }

    private static IEnumerable<GeometryDrawing> GeometryDrawings(Drawing? drawing)
    {
        if (drawing is GeometryDrawing geometryDrawing)
        {
            yield return geometryDrawing;
        }
        else if (drawing is DrawingGroup group)
        {
            foreach (var child in group.Children.SelectMany(GeometryDrawings))
            {
                yield return child;
            }
        }
    }

    /// <summary>
    /// A control that uses the wheel itself without a scroll viewer, as a spinner or a grid scrolling its rows does.
    /// </summary>
    private sealed class WheelSpinner : Border
    {
        public int Turns { get; private set; }

        public bool HandlesWheel { get; set; } = true;

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            this.Turns++;
            e.Handled = this.HandlesWheel;
        }
    }

    private sealed class IndexModel : INotifyPropertyChanged
    {
        private int index;

        public event PropertyChangedEventHandler? PropertyChanged;

        public int Index
        {
            get
            {
                return this.index;
            }

            set
            {
                this.index = value;
                this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.Index)));
            }
        }
    }
}
