// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogTests.cs" company="Sundews">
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
public class DialogTests(int cacheCapacity)
{
    private static readonly PickedColor Blue = new("blue");
    private static readonly PickedColor Red = new("red");
    private readonly NavigationApp app = new(cacheCapacity);

    [Test]
    public async Task ShowDialogAsync_When_TheDialogIsCompleted_Then_TheResultShouldComeBack()
    {
        var order = await this.app.OpenOrder(1);
        var showing = this.Show(this.app);
        var dialog = this.app.Dialogs.Open.Should().ContainSingle().Which;
        order.From.Should().BeEmpty("a dialog does not leave the page below it");

        await Picker(dialog).Scope.CompleteAsync(Red);

        (await showing).Should().Be(new NavigationResult<PickedColor>.Completed(Red));
        (this.app.Dialogs.Open.Count, this.app.Dialogs.Closed, dialog.IsClosed).Should().Be((0, 1, true));
        this.app.Navigator.CurrentPage!.Dialogs.Should().BeEmpty();
        NavigationApp.Describe(this.app.Navigator).Should().Be("[order?OrderId=1&ReadOnly=False]");
    }

    [Test]
    public async Task OwnerPage_When_AHostShowsIt_Then_ThePresenterShouldHearAboutIt()
    {
        await this.app.OpenOrder(1);
        _ = this.Show(this.app);
        var dialog = this.app.Dialogs.Open[0];
        var changes = 0;
        dialog.OwnerPage.HostChanged += (_, _) => changes++;

        dialog.OwnerPage.Should().BeSameAs(this.app.Navigator.CurrentPage);
        dialog.Navigator.Session.Should().BeSameAs(this.app.Session);
        dialog.OwnerPage.Host.Should().BeNull();
        dialog.OwnerPage.Host = this;
        dialog.OwnerPage.Host = this;
        dialog.OwnerPage.Host = null;

        changes.Should().Be(2);
    }

    [Test]
    public async Task ShowDialogAsync_When_TheDialogHasSeveralPages_Then_TheLastOneCanGiveTheResult()
    {
        await this.app.OpenOrder(1);
        var showing = this.Show(this.app);
        var dialog = this.app.Dialogs.Open[0];
        await dialog.Navigator.NavigateAsync<OrdersViewModel>();
        this.app.Session.CanGoBack.Should().BeTrue();
        await this.app.Session.GoBackAsync();
        Picker(dialog).Parameters.Should().Be(Blue);
        await dialog.Navigator.GoForwardAsync();

        await ((OrdersViewModel)dialog.Navigator.CurrentPage!.ViewModel).Scope.CompleteAsync(Red);

        (await showing).Should().Be(new NavigationResult<PickedColor>.Completed(Red));
    }

    [Test]
    public async Task CloseAsync_When_APageRefuses_Then_TheDialogShouldStayOpen()
    {
        await this.app.OpenOrder(1);
        var showing = this.Show(this.app);
        var dialog = this.app.Dialogs.Open[0];
        var picker = Picker(dialog);
        picker.CanLeave = (_, _) => ValueTask.FromResult(false);

        (await dialog.CloseAsync()).Should().BeFalse();
        this.app.Dialogs.Closed.Should().Be(0);
        picker.CanLeave = (_, _) => ValueTask.FromResult(true);
        (await dialog.CloseAsync()).Should().BeTrue();

        (await showing).Should().Be(new NavigationResult<PickedColor>.Cancelled());
        picker.From.Should().ContainSingle().Which.Mode.Should().Be(NavigationMode.Close);
        picker.IsDisposed.Should().BeTrue();
    }

    [Test]
    public async Task GoBackAsync_When_ADialogIsOpen_Then_TheDialogShouldCloseFirst()
    {
        await this.app.OpenOrder(1);
        await this.app.OpenOrder(2);
        var showing = this.Show(this.app);

        (await this.app.Session.GoBackAsync()).Should().BeTrue();

        (await showing).Should().Be(new NavigationResult<PickedColor>.Cancelled());
        this.app.Page<OrderViewModel>().Parameters.OrderId.Should().Be(2);
        (await this.app.Session.GoBackAsync()).Should().BeTrue();
        this.app.Page<OrderViewModel>().Parameters.OrderId.Should().Be(1);
        (await this.app.Session.GoBackAsync()).Should().BeFalse();
    }

    [Test]
    public async Task NavigateAsync_When_ADialogIsOpen_Then_ItsPageShouldBeAskedAndTheDialogClosed()
    {
        await this.app.OpenOrder(1);
        var showing = this.Show(this.app);
        var picker = Picker(this.app.Dialogs.Open[0]);
        picker.CanLeave = (_, _) => ValueTask.FromResult(false);
        (await this.app.Navigator.NavigateAsync<OrdersViewModel>()).Should().BeOfType<NavigationResult.Refused>().Which.By.Id.Source.Name.Should().Be("color-picker");
        picker.CanLeave = (_, _) => ValueTask.FromResult(true);

        await this.app.OpenOrders();

        (await showing).Should().Be(new NavigationResult<PickedColor>.Cancelled());
        this.app.Dialogs.Open.Should().BeEmpty();
    }

    [Test]
    public async Task CanLeaveAsync_When_ItAsksInADialog_Then_TheAnswerShouldDecide()
    {
        var order = await this.app.OpenOrder(1);
        order.CanLeave = async (_, _) => await this.Show(this.app) is NavigationResult<PickedColor>.Completed;
        var refused = this.app.Navigator.NavigateAsync<OrdersViewModel>().AsTask();
        await this.app.Session.GoBackAsync();
        (await refused).Should().BeOfType<NavigationResult.Refused>();

        var agreed = this.app.Navigator.NavigateAsync<OrdersViewModel>().AsTask();
        await Picker(this.app.Dialogs.Open[0]).Scope.CompleteAsync(Red);

        (await agreed).Should().BeOfType<NavigationResult.Navigated>();
        this.app.Dialogs.Open.Should().BeEmpty();
    }

    [Test]
    public async Task RestoreAsync_When_ADialogWasOpen_Then_ItShouldBeShownAgainAndTheOwnerShouldGetTheResult()
    {
        await this.app.OpenOrder(1);
        _ = this.Show(this.app);
        await this.app.Dialogs.Open[0].Navigator.NavigateAsync<OrdersViewModel>();

        var restarted = await this.app.Restart(cacheCapacity);

        var dialog = restarted.Dialogs.Open.Should().ContainSingle().Which;
        NavigationApp.Describe(dialog.Navigator).Should().Be("color-picker?Name=blue [orders#Filter=]");
        await ((OrdersViewModel)dialog.Navigator.CurrentPage!.ViewModel).Scope.CompleteAsync(Red);
        restarted.Dialogs.Open.Should().BeEmpty();
        var (request, result) = restarted.Page<OrderViewModel>().Results.Should().ContainSingle().Which;
        (request.Id.ToString(), result).Should().Be(("color-picker?Name=blue", Red));
    }

    [Test]
    public async Task NavigateAsync_When_LeavingThePageThrows_Then_ItsDialogShouldStillBeClosed()
    {
        var order = await this.app.OpenOrder(1);
        order.WhenLeft = _ => throw new NotSupportedException();
        var showing = this.Show(this.app);

        var navigate = async () => await this.app.Navigator.NavigateAsync<OrdersViewModel>();

        await navigate.Should().ThrowAsync<NotSupportedException>();
        this.app.Dialogs.Open.Should().BeEmpty();
        (await showing.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new NavigationResult<PickedColor>.Cancelled());
    }

    [Test]
    public async Task RestoreAsync_When_ThePresenterFails_Then_TheAppShouldStillStart()
    {
        await this.app.OpenOrder(1);
        _ = this.Show(this.app);
        await this.app.Session.SaveAsync();
        var restarted = new NavigationApp(cacheCapacity, this.app.Store) { Dialogs = { ShowError = new NotSupportedException() } };

        var result = await restarted.Session.RestoreAsync<OrdersViewModel>();

        result.Should().BeOfType<RestoreResult.Recovered>().Which.Error.Should().BeOfType<NotSupportedException>();
        NavigationApp.Describe(restarted.Navigator).Should().Be("[orders]");
        restarted.Dialogs.Closed.Should().Be(0, "it was never shown");
    }

    [Test]
    public async Task ShowDialogAsync_When_ThePresenterFails_Then_NoDialogShouldBeLeft()
    {
        await this.app.OpenOrder(1);
        this.app.Dialogs.ShowError = new NotSupportedException();

        var show = async () => await this.Show(this.app);

        await show.Should().ThrowAsync<NotSupportedException>();
        this.app.Navigator.CurrentPage!.Dialogs.Should().BeEmpty();
        this.app.Session.CanGoBack.Should().BeFalse();
    }

    [Test]
    public async Task ShowDialogAsync_When_TheFirstPageGivesItsResultAtOnce_Then_NothingShouldBeShown()
    {
        var hasty = new NavigationApp(cacheCapacity, null, builder => builder.UseFactory<ColorPickerViewModel, PickedColor>((parameters, scope) => new ColorPickerViewModel(parameters, scope)
        {
            WhenShown = _ => scope.CompleteAsync(Red).AsTask().IsCompletedSuccessfully.Should().BeTrue(),
        }));
        await hasty.OpenOrder(1);

        (await this.Show(hasty)).Should().Be(new NavigationResult<PickedColor>.Completed(Red));

        (hasty.Dialogs.Open.Count, hasty.Dialogs.Closed).Should().Be((0, 0));
    }

    private static ColorPickerViewModel Picker(NavigationDialog dialog) => (ColorPickerViewModel)dialog.Navigator.CurrentPage!.ViewModel;

    private Task<NavigationResult<PickedColor>> Show(NavigationApp navigationApp)
        => navigationApp.Navigator.ShowDialogAsync<ColorPickerViewModel, PickedColor, PickedColor>(Blue).AsTask();
}
