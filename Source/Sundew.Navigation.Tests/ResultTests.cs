// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ResultTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests;

using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Navigation.Tests.App;
using TUnit.Core;

[Arguments(0)]
[Arguments(int.MaxValue)]
public class ResultTests(int cacheCapacity)
{
    private static readonly PickedColor Blue = new("blue");
    private static readonly PickedColor Red = new("red & green");
    private readonly NavigationApp app = new(cacheCapacity);

    [Test]
    public async Task CompleteAsync_When_TheTaskIsAwaited_Then_TheSameViewModelShouldGetTheResult()
    {
        var order = await this.app.OpenOrder(1);
        var opening = this.Pick(this.app.Navigator);
        this.app.Navigator.BackStack[0].ResultRequest!.Id.ToString().Should().Be("color-picker?Name=blue");

        await this.app.Page<ColorPickerViewModel>().Scope.CompleteAsync(Red);

        (await opening).Should().Be(new NavigationResult<PickedColor>.Completed(Red));
        this.app.Page<OrderViewModel>().Should().BeSameAs(order, "the code that awaits the result runs in this view model, so it must be the one that is shown");
        order.Results.Should().BeEmpty();
        order.IsDisposed.Should().BeFalse();
        this.app.Navigator.Current!.ResultRequest.Should().BeNull();
        this.app.Navigator.ForwardStack.Should().BeEmpty();
    }

    [Test]
    public async Task CompleteAsync_When_TheAppWasKilled_Then_TheRestoredCallerShouldGetTheResult()
    {
        await this.app.OpenOrder(1);
        _ = this.Pick(this.app.Navigator);
        var restarted = await this.app.Restart(cacheCapacity);
        restarted.Page<ColorPickerViewModel>().Parameters.Should().Be(Blue);

        await restarted.Page<ColorPickerViewModel>().Scope.CompleteAsync(Red);

        var order = restarted.Page<OrderViewModel>();
        order.Parameters.OrderId.Should().Be(1);
        var (request, result) = order.Results.Should().ContainSingle().Which;
        result.Should().Be(Red);
        request.Id.ToString().Should().Be("color-picker?Name=blue");
        restarted.Navigator.Current!.ResultRequest.Should().BeNull();
        restarted.Navigator.ForwardStack.Should().BeEmpty();
    }

    [Test]
    public async Task GoBackAsync_When_AResultIsAwaited_Then_ItShouldBeCancelled()
    {
        await this.app.OpenOrder(1);
        var opening = this.Pick(this.app.Navigator);

        await this.app.Navigator.GoBackAsync();

        (await opening).Should().Be(new NavigationResult<PickedColor>.Cancelled());
        this.app.Navigator.ForwardStack.Should().BeEmpty("nobody would get the result of the page any more");
    }

    [Test]
    public async Task NavigateAsync_When_TheHistoryIsClearedWhileAResultIsAwaited_Then_ItShouldBeCancelled()
    {
        var order = await this.app.OpenOrder(1);
        var opening = this.Pick(this.app.Navigator);

        await this.app.OpenOrders(NavigationOptions.ClearHistory);

        (await opening).Should().Be(new NavigationResult<PickedColor>.Cancelled());
        order.IsDisposed.Should().BeTrue();
    }

    [Test]
    public async Task CompleteAsync_When_CalledFromALaterPage_Then_TheNearestRequestShouldGetTheResult()
    {
        await this.app.OpenOrder(1);
        var opening = this.Pick(this.app.Navigator);
        var detail = await this.app.OpenOrder(2);

        await detail.Scope.CompleteAsync(Red);

        (await opening).Should().Be(new NavigationResult<PickedColor>.Completed(Red));
        this.app.Page<OrderViewModel>().Parameters.OrderId.Should().Be(1);
        this.app.Navigator.CanGoForward.Should().BeFalse();
    }

    [Test]
    public async Task CompleteAsync_When_ThePageIsAskedToBeLeft_Then_ItShouldKnowThatItIsCompleting()
    {
        await this.app.OpenOrder(1);
        var opening = this.Pick(this.app.Navigator);
        var picker = this.app.Page<ColorPickerViewModel>();
        picker.CanLeave = (request, _) => ValueTask.FromResult(request.IsCompleting);

        (await this.app.Navigator.GoBackAsync()).Should().BeOfType<NavigationResult.Refused>();
        opening.IsCompleted.Should().BeFalse();
        (await picker.Scope.CompleteAsync(Red)).Should().BeOfType<NavigationResult.Navigated>();

        (await opening).Should().Be(new NavigationResult<PickedColor>.Completed(Red));
    }

    [Test]
    public async Task CompleteAsync_When_TheCallerNavigatesOnAtOnce_Then_ItShouldStillGetTheResult()
    {
        var order = await this.app.OpenOrder(1);
        var opening = this.Pick(this.app.Navigator);
        order.WhenShown = _ => this.app.Navigator.NavigateAsync<OrdersViewModel>().AsTask().IsCompletedSuccessfully.Should().BeTrue();

        await this.app.Page<ColorPickerViewModel>().Scope.CompleteAsync(Red);

        (await opening.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new NavigationResult<PickedColor>.Completed(Red));
        this.app.Navigator.CurrentPage!.ViewModel.Should().BeOfType<OrdersViewModel>();
    }

    [Test]
    public async Task CompleteAsync_When_NobodyWaits_Then_ItShouldGoBack()
    {
        await this.app.OpenOrder(1);
        await this.app.Navigator.NavigateAsync<ColorPickerViewModel, PickedColor>(Blue);

        await this.app.Page<ColorPickerViewModel>().Scope.CompleteAsync(Red);

        this.app.Page<OrderViewModel>().Parameters.OrderId.Should().Be(1);
    }

    [Test]
    public async Task CompleteAsync_When_TheResultHasAnotherType_Then_ItShouldThrowAndThePageShouldStay()
    {
        await this.app.OpenOrder(1);
        _ = this.Pick(this.app.Navigator);
        var picker = this.app.Page<ColorPickerViewModel>();

        var complete = async () => await picker.Scope.CompleteAsync(new OrderParameters(1));

        await complete.Should().ThrowAsync<InvalidOperationException>();
        this.app.Page<ColorPickerViewModel>().Should().BeSameAs(picker);
    }

    [Test]
    public async Task CompleteAsync_When_ThePageWasLeft_Then_ItShouldBeSuperseded()
    {
        await this.app.OpenOrder(1);
        _ = this.Pick(this.app.Navigator);
        var picker = this.app.Page<ColorPickerViewModel>();
        await this.app.Navigator.GoBackAsync();

        (await picker.Scope.CompleteAsync(Red)).Should().Be(new NavigationResult.Superseded());
    }

    [Test]
    public async Task NavigateForResultAsync_When_ThePageRefuses_Then_ItShouldNotBeShown()
    {
        var order = await this.app.OpenOrder(1);
        order.CanLeave = (_, _) => ValueTask.FromResult(false);

        var result = await this.Pick(this.app.Navigator);

        result.Should().BeOfType<NavigationResult<PickedColor>.NotShown>().Which.Reason.Should().BeOfType<NavigationResult.Refused>();
        this.app.Navigator.Current!.ResultRequest.Should().BeNull();
    }

    [Test]
    public async Task NavigateForResultAsync_When_TheOuterPageIsLeftMeanwhile_Then_TheWaitingPageShouldBeKept()
    {
        await this.app.Navigator.NavigateAsync<ShellViewModel>();
        var tabs = this.app.Page<ShellViewModel>().Tabs;
        await tabs.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1));
        var order = (OrderViewModel)tabs.CurrentPage!.ViewModel;
        var opening = this.Pick(tabs);
        await this.app.OpenOrders();
        order.IsDisposed.Should().BeFalse();

        await this.app.Navigator.GoBackAsync();
        var picker = (ColorPickerViewModel)this.app.Page<ShellViewModel>().Tabs.CurrentPage!.ViewModel;
        await picker.Scope.CompleteAsync(Red);

        (await opening).Should().Be(new NavigationResult<PickedColor>.Completed(Red));
        this.app.Page<ShellViewModel>().Tabs.CurrentPage!.ViewModel.Should().BeSameAs(order);
    }

    private Task<NavigationResult<PickedColor>> Pick(INavigator navigator)
        => navigator.NavigateForResultAsync<ColorPickerViewModel, PickedColor, PickedColor>(Blue).AsTask();
}
