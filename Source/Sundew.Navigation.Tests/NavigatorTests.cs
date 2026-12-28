// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigatorTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Base.Identification;
using Sundew.Navigation.Tests.App;
using TUnit.Core;

/// <summary>
/// Moving through the history. Each test runs without and with a page cache, which must not make a difference to the history.
/// </summary>
[Arguments(0)]
[Arguments(int.MaxValue)]
public class NavigatorTests(int cacheCapacity)
{
    private readonly NavigationApp app = new(cacheCapacity);

    [Test]
    public async Task NavigateAsync_When_AnotherPageIsShown_Then_ItShouldGoToTheBackStack()
    {
        (await this.app.OpenOrders()).Filter = "open";

        var result = await this.app.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(42));

        result.Should().Be(new NavigationResult.Navigated(this.app.Navigator.Current!));
        NavigationApp.Describe(this.app.Navigator).Should().Be("orders#Filter=open [order?OrderId=42&ReadOnly=False]");
        this.app.Page<OrderViewModel>().Parameters.Should().Be(new OrderParameters(42));
        this.app.Navigator.CanGoBack.Should().BeTrue();
        this.app.Navigator.CanGoForward.Should().BeFalse();
    }

    [Test]
    public async Task GoBackAsync_When_ThePageHadState_Then_TheStateShouldBeBack()
    {
        var order = await this.app.OpenOrder(42);
        order.SelectedTab = 2;
        order.Lines.SelectedLineId = 7;
        order.Lines.ScrollOffset = 310.5;
        await this.app.OpenOrders();

        await this.app.Navigator.GoBackAsync();

        NavigationApp.Describe(this.app.Navigator).Should().Be("[order?OrderId=42&ReadOnly=False#SelectedTab=2&Lines=(SelectedLineId=7&ScrollOffset=310.5)] orders#Filter=");
        var page = this.app.Page<OrderViewModel>();
        (page.SelectedTab, page.Lines.SelectedLineId, page.Lines.ScrollOffset).Should().Be((2, 7, 310.5));
        page.Should().Match(x => ReferenceEquals(x, order) == (cacheCapacity > 0));
    }

    [Test]
    public async Task GoBackAsync_Then_TheViewModelShouldGetTheSameCallsCachedOrNot()
    {
        var order = await this.app.OpenOrder(42);
        await this.app.OpenOrders();

        await this.app.Navigator.GoBackAsync();

        var context = this.app.Page<OrderViewModel>().To[^1];
        context.Mode.Should().Be(NavigationMode.Back);
        context.From!.Id.Source.Name.Should().Be("orders");
        context.To.Should().Be(this.app.Navigator.Current);
        context.WasRecreated.Should().Be(cacheCapacity == 0);
        order.From.Should().ContainSingle().Which.Mode.Should().Be(NavigationMode.New);
        order.IsDisposed.Should().Be(cacheCapacity == 0);
    }

    [Test]
    public async Task GoBackAsync_And_GoForwardAsync_When_SeveralStepsAreTaken_Then_TheHistoryShouldKeepItsOrder()
    {
        for (var orderId = 1; orderId <= 4; orderId++)
        {
            (await this.app.OpenOrder(orderId)).SelectedTab = orderId;
        }

        await this.app.Navigator.GoBackAsync(3);
        this.app.Page<OrderViewModel>().Parameters.OrderId.Should().Be(1);
        this.app.Page<OrderViewModel>().SelectedTab.Should().Be(1);
        this.app.Navigator.ForwardStack.Should().HaveCount(3);
        this.app.Navigator.CanGoBack.Should().BeFalse();

        await this.app.Navigator.GoForwardAsync(2);
        this.app.Page<OrderViewModel>().Parameters.OrderId.Should().Be(3);
        this.app.Page<OrderViewModel>().SelectedTab.Should().Be(3);
        this.app.Page<OrderViewModel>().To[^1].Mode.Should().Be(NavigationMode.Forward);
        this.app.Navigator.BackStack.Should().HaveCount(2);
        this.app.Navigator.ForwardStack.Should().HaveCount(1);
    }

    [Test]
    public async Task NavigateAsync_When_ThereIsAForwardStack_Then_ItShouldBeCleared()
    {
        await this.app.OpenOrder(1);
        var second = await this.app.OpenOrder(2);
        await this.app.Navigator.GoBackAsync();

        await this.app.OpenOrder(3);

        NavigationApp.Describe(this.app.Navigator).Should().Be("order?OrderId=1&ReadOnly=False#SelectedTab=0&Lines=(SelectedLineId=0&ScrollOffset=0) [order?OrderId=3&ReadOnly=False]");
        second.IsDisposed.Should().BeTrue();
    }

    [Test]
    public async Task NavigateAsync_When_ReplacingCurrent_Then_BothStacksShouldStay()
    {
        await this.app.OpenOrders();
        await this.app.OpenOrder(1);
        await this.app.OpenOrder(2);
        await this.app.Navigator.GoBackAsync();
        var replaced = this.app.Page<OrderViewModel>();

        await this.app.OpenOrder(9, NavigationOptions.ReplaceCurrent);

        this.app.Page<OrderViewModel>().To[^1].Mode.Should().Be(NavigationMode.Replace);
        this.app.Navigator.Current!.Id.ToString().Should().Be("order?OrderId=9&ReadOnly=False");
        this.app.Navigator.BackStack.Should().HaveCount(1);
        this.app.Navigator.ForwardStack.Should().HaveCount(1);
        replaced.IsDisposed.Should().BeTrue();
    }

    [Test]
    public async Task NavigateAsync_When_ClearingTheHistory_Then_OnlyTheNewPageShouldBeLeft()
    {
        var first = await this.app.OpenOrder(1);
        await this.app.OpenOrder(2);
        await this.app.OpenOrder(3);
        await this.app.Navigator.GoBackAsync();

        await this.app.OpenOrders(NavigationOptions.ClearHistory);

        NavigationApp.Describe(this.app.Navigator).Should().Be("[orders]");
        first.IsDisposed.Should().BeTrue();
        this.app.Navigator.Cache.Count.Should().Be(0);
    }

    [Test]
    public async Task NavigateAsync_When_ThePageRefuses_Then_NothingShouldChange()
    {
        var order = await this.app.OpenOrder(42);
        NavigationRequest? asked = null;
        order.CanLeave = (request, _) =>
        {
            asked = request;
            return ValueTask.FromResult(false);
        };

        var result = await this.app.Navigator.NavigateAsync<OrdersViewModel>();

        result.Should().Be(new NavigationResult.Refused(this.app.Navigator.Current!));
        asked!.To!.ToString().Should().Be("orders");
        this.app.Page<OrderViewModel>().Should().BeSameAs(order);
        order.From.Should().BeEmpty();
        order.IsDisposed.Should().BeFalse();
    }

    [Test]
    public async Task NavigateAsync_When_ANewerRequestComes_Then_TheOlderOneShouldBeSuperseded()
    {
        var order = await this.app.OpenOrder(42);
        var answer = new TaskCompletionSource<bool>();
        var firstToken = CancellationToken.None;
        order.CanLeave = (_, cancellationToken) =>
        {
            firstToken = cancellationToken;
            return new ValueTask<bool>(answer.Task);
        };
        var older = this.app.Navigator.NavigateAsync<OrdersViewModel>().AsTask();
        order.CanLeave = (_, _) => ValueTask.FromResult(true);

        var newer = await this.app.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(43));
        firstToken.IsCancellationRequested.Should().BeTrue();
        answer.SetResult(true);

        (await older).Should().Be(new NavigationResult.Superseded());
        newer.Should().BeOfType<NavigationResult.Navigated>();
        this.app.Page<OrderViewModel>().Parameters.OrderId.Should().Be(43);
        this.app.Navigator.BackStack.Should().HaveCount(1);
    }

    [Test]
    public async Task NavigateAsync_When_TheGuardThrowsBecauseItWasSuperseded_Then_ItShouldBeSuperseded()
    {
        var order = await this.app.OpenOrder(42);
        order.CanLeave = async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return true;
        };
        var older = this.app.Navigator.NavigateAsync<OrdersViewModel>().AsTask();
        order.CanLeave = (_, _) => ValueTask.FromResult(true);

        await this.app.Navigator.NavigateAsync<OrdersViewModel>();

        (await older).Should().Be(new NavigationResult.Superseded());
        this.app.Navigator.BackStack.Should().HaveCount(1);
    }

    [Test]
    public async Task NavigateAsync_When_TheCallerCancels_Then_ItShouldThrowAndNothingShouldChange()
    {
        var order = await this.app.OpenOrder(42);
        using var cancellationTokenSource = new CancellationTokenSource();
        order.CanLeave = (_, _) =>
        {
            cancellationTokenSource.Cancel();
            return ValueTask.FromResult(true);
        };

        var navigate = async () => await this.app.Navigator.NavigateAsync<OrdersViewModel>(default, cancellationTokenSource.Token);

        await navigate.Should().ThrowAsync<OperationCanceledException>();
        this.app.Page<OrderViewModel>().Should().BeSameAs(order);
        order.CanLeave = (_, _) => ValueTask.FromResult(true);
        (await this.app.Navigator.NavigateAsync<OrdersViewModel>()).Should().BeOfType<NavigationResult.Navigated>();
    }

    [Test]
    public async Task GoBackAsync_When_TheStackIsTooShort_Then_ThereShouldBeNothingToGoTo()
    {
        (await this.app.Navigator.GoBackAsync()).Should().Be(new NavigationResult.NothingToGoTo());
        await this.app.OpenOrder(1);
        await this.app.OpenOrder(2);

        (await this.app.Navigator.GoBackAsync(2)).Should().Be(new NavigationResult.NothingToGoTo());
        (await this.app.Navigator.GoBackAsync(int.MaxValue)).Should().Be(new NavigationResult.NothingToGoTo());
        (await this.app.Navigator.GoForwardAsync(int.MaxValue)).Should().Be(new NavigationResult.NothingToGoTo());

        this.app.Page<OrderViewModel>().Parameters.OrderId.Should().Be(2);
    }

    [Test]
    public async Task NavigateAsync_When_TheViewModelCannotBeCreated_Then_TheNavigatorShouldStayAsItWas()
    {
        var order = await this.app.OpenOrder(42);

        var navigate = async () => await this.app.Navigator.NavigateAsync<FailingViewModel>();

        await navigate.Should().ThrowAsync<NotSupportedException>();
        this.app.Page<OrderViewModel>().Should().BeSameAs(order);
        order.From.Should().BeEmpty();
        (await this.app.Navigator.NavigateAsync<OrdersViewModel>()).Should().BeOfType<NavigationResult.Navigated>();
    }

    [Test]
    public async Task NavigateAsync_When_OnNavigatedToThrows_Then_TheNavigationShouldBeCarriedOutAndTheErrorReported()
    {
        var throwing = new NavigationApp(cacheCapacity, null, builder => builder.UseFactory<OrdersViewModel>(scope => new OrdersViewModel(scope)
        {
            WhenShown = _ => throw new NotSupportedException(),
        }));
        await throwing.OpenOrder(42);
        var raised = 0;
        throwing.Navigator.Navigated += (_, _) => raised++;

        var navigate = async () => await throwing.Navigator.NavigateAsync<OrdersViewModel>();

        await navigate.Should().ThrowAsync<NotSupportedException>();
        throwing.Navigator.CurrentPage!.ViewModel.Should().BeOfType<OrdersViewModel>();
        throwing.Navigator.BackStack.Should().HaveCount(1);
        raised.Should().Be(1);
        (await throwing.Navigator.GoBackAsync()).Should().BeOfType<NavigationResult.Navigated>();
    }

    [Test]
    public async Task NavigateAsync_When_TheNewPageNavigatesOnAtOnce_Then_OnlyTheLastPageShouldBeTold()
    {
        var redirected = false;
        var redirecting = new NavigationApp(cacheCapacity, null, builder => builder.UseFactory<OrdersViewModel>(scope => new OrdersViewModel(scope)
        {
            WhenShown = _ =>
            {
                if (!redirected)
                {
                    redirected = true;
                    scope.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(5), NavigationOptions.ReplaceCurrent).AsTask().IsCompletedSuccessfully.Should().BeTrue();
                }
            },
        }));
        var told = new List<string>();
        redirecting.Navigator.Navigated += (_, e) => told.Add(e.To.Id.ToString());

        await redirecting.Navigator.NavigateAsync<OrdersViewModel>();

        told.Should().Equal("order?OrderId=5&ReadOnly=False");
        NavigationApp.Describe(redirecting.Navigator).Should().Be("[order?OrderId=5&ReadOnly=False]");
    }

    [Test]
    public async Task NavigateAsync_When_CalledFromTheConstructor_Then_ItShouldThrow()
    {
        var early = new NavigationApp(cacheCapacity, null, builder => builder.UseFactory<OrdersViewModel>(scope =>
        {
            _ = scope.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1));
            return new OrdersViewModel(scope);
        }));

        var navigate = async () => await early.Navigator.NavigateAsync<OrdersViewModel>();

        await navigate.Should().ThrowAsync<InvalidOperationException>().WithMessage("*OnNavigatedTo*");
        early.Navigator.Current.Should().BeNull();
    }

    [Test]
    public async Task NavigateAsync_When_TheRouteIsText_Then_TheParametersShouldBeRead()
    {
        var result = await this.app.Navigator.NavigateAsync(IdRoute.Parse("order?OrderId=42&ReadOnly=True#SelectedTab=3", CultureInfo.InvariantCulture));

        result.Should().BeOfType<NavigationResult.Navigated>();
        this.app.Page<OrderViewModel>().Parameters.Should().Be(new OrderParameters(42, true));
        this.app.Page<OrderViewModel>().SelectedTab.Should().Be(3);
        this.app.Page<OrderViewModel>().To[^1].WasRecreated.Should().BeFalse();
    }

    [Test]
    public async Task NavigateAsync_When_TheRouteIsUnknown_Then_NothingShouldBeNavigated()
    {
        await this.app.OpenOrders();

        var result = await this.app.Navigator.NavigateAsync(IdRoute.Parse("order?OrderId=1>nowhere", CultureInfo.InvariantCulture));

        result.Should().BeOfType<NavigationResult.UnknownRoute>().Which.Id.ToString().Should().Be("nowhere");
        NavigationApp.Describe(this.app.Navigator).Should().Be("[orders]");
    }

    [Test]
    public async Task NavigateAsync_When_TheParametersCannotBeRead_Then_ThePageShouldStay()
    {
        var orders = await this.app.OpenOrders();

        var result = await this.app.Navigator.NavigateAsync(IdRoute.Parse("order?OrderId=many", CultureInfo.InvariantCulture));

        result.Should().BeOfType<NavigationResult.InvalidParameters>().Which.Error.Should().BeOfType<FormatException>();
        this.app.Page<OrdersViewModel>().Should().BeSameAs(orders);
    }

    [Test]
    public async Task NavigateAsync_When_TheStateInALinkCannotBeRead_Then_ThePageShouldStartWithoutIt()
    {
        await this.app.Navigator.NavigateAsync(IdRoute.Parse("order?OrderId=1#SelectedTab=first", CultureInfo.InvariantCulture));

        var order = this.app.Page<OrderViewModel>();
        order.SelectedTab.Should().Be(0);
        order.To[^1].StateError.Should().BeOfType<FormatException>();
    }

    [Test]
    public async Task NavigateAsync_When_TheCultureIsDanish_Then_StateShouldSurvive()
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");
        try
        {
            (await this.app.OpenOrder(1)).Lines.ScrollOffset = 310.5;
            await this.app.OpenOrders();
            await this.app.Navigator.GoBackAsync();

            this.app.Navigator.Current!.Id.ToString().Should().Contain("ScrollOffset=310.5");
            this.app.Page<OrderViewModel>().Lines.ScrollOffset.Should().Be(310.5);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Test]
    public async Task PropertyChanged_When_Navigating_Then_BindingsShouldBeTold()
    {
        await this.app.OpenOrders();
        var changed = new HashSet<string?>();
        this.app.Navigator.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        await this.app.OpenOrder(1);

        changed.Should().BeEquivalentTo("Current", "CurrentPage", "BackStack", "ForwardStack", "CanGoBack", "CanGoForward");
    }
}
