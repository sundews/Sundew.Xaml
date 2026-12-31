// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BrowserHistoryTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Development.Tests;

using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.Navigation;
using Sundew.Xaml.Development.Navigation;
using TUnit.Core;

public class BrowserHistoryTests
{
    [Test]
    public async Task RestoreAsync_When_TheAddressHasNoRoute_Then_TheStartPageShouldBeWrittenToIt()
    {
        var app = await WebApp.Start();

        app.Pages.Should().Be("[orders]");
        app.Browser.History.Should().Be("[orders]");
        app.Browser.IsIntercepting.Should().BeTrue();
    }

    [Test]
    public async Task NavigateAsync_Then_EachPageShouldBeAnEntry()
    {
        var app = await WebApp.Start();

        await app.Open(1, 2);

        app.Browser.History.Should().Be("orders order?OrderId=1 [order?OrderId=2]");
        app.Browser.Scrolls.Should().Equal("restore", "top", "top");
    }

    [Test]
    public async Task Go_Then_TheNavigatorShouldFollow()
    {
        var app = await WebApp.Start();
        await app.Open(1, 2);
        app.Page<OrderViewModel>().Note = "kept";

        app.Browser.Go(-2);
        app.Pages.Should().Be("[orders] order?OrderId=1 order?OrderId=2");
        app.Browser.Go(2);

        app.Pages.Should().Be("orders order?OrderId=1 [order?OrderId=2]");
        app.Page<OrderViewModel>().Note.Should().Be("kept");
        app.Browser.History.Should().Be("orders order?OrderId=1 [order?OrderId=2]");
        app.Browser.Scrolls.TakeLast(2).Should().Equal("restore", "restore");
    }

    [Test]
    public async Task GoBackAsync_And_GoForwardAsync_Then_TheBrowserShouldFollow()
    {
        var app = await WebApp.Start();
        await app.Open(1, 2);

        await app.Navigator.GoBackAsync(2);
        app.Browser.History.Should().Be("[orders] order?OrderId=1 order?OrderId=2");
        await app.Navigator.GoForwardAsync();

        app.Browser.History.Should().Be("orders [order?OrderId=1] order?OrderId=2");
    }

    [Test]
    public async Task NavigateAsync_When_ReplacingCurrent_Then_TheAddressShouldBeReplaced()
    {
        var app = await WebApp.Start();
        await app.Open(1);

        await app.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(2), NavigationOptions.ReplaceCurrent);

        app.Browser.History.Should().Be("orders [order?OrderId=2]");
        app.Browser.Scrolls.Should().EndWith("top");
    }

    [Test]
    public async Task NavigateAsync_When_ClearingTheHistory_Then_BackShouldLeaveTheApp()
    {
        var app = await WebApp.Start();
        await app.Open(1, 2);

        await app.Navigator.NavigateAsync<OrdersViewModel>(NavigationOptions.ClearHistory);
        app.Browser.History.Should().Be("[orders] order?OrderId=1 order?OrderId=2");

        // The browser keeps what was in front of it, but the pages are gone.
        app.Browser.Go(1);
        app.Pages.Should().Be("[orders]");
        app.Browser.History.Should().StartWith("[orders]");
    }

    [Test]
    public async Task Go_When_ThePageRefuses_Then_TheBrowserShouldComeBack()
    {
        var app = await WebApp.Start();
        await app.Open(1, 2);
        app.Page<OrderViewModel>().IsLocked = true;

        app.Browser.Go(-2);

        app.Pages.Should().Be("orders order?OrderId=1 [order?OrderId=2]");
        app.Browser.History.Should().Be("orders order?OrderId=1 [order?OrderId=2]");
    }

    [Test]
    public async Task ClickLink_When_ThePageRefuses_Then_TheBrowserShouldComeBack()
    {
        var app = await WebApp.Start();
        await app.Open(1);
        app.Page<OrderViewModel>().IsLocked = true;

        app.Browser.ClickLink("order?OrderId=5");

        app.Pages.Should().Be("orders [order?OrderId=1]");
        app.Browser.Address.Should().Be("order?OrderId=1");
        app.FailedLinks.Should().BeEmpty();
    }

    [Test]
    [Arguments("order?OrderId=5", "orders [order?OrderId=5]", "orders [order?OrderId=5]")]
    [Arguments("workspace;order?OrderId=5", "orders [workspace]", "orders [workspace;order?OrderId=5]")]
    [Arguments("orders", "[orders]", "[orders] orders")]
    [Arguments("", "[orders]", "[orders] ")]
    public async Task ClickLink_Then_ItsPagesShouldBeOpenedUnlessTheyAreShown(string link, string pages, string history)
    {
        var app = await WebApp.Start();

        app.Browser.ClickLink(link);

        app.Pages.Should().Be(pages);
        app.Browser.History.Should().Be(history);
        (await app.Reload()).Pages.Should().Be(pages);
    }

    [Test]
    public async Task ClickLink_When_TheRouteIsUnknown_Then_TheServerShouldGetIt()
    {
        var app = await WebApp.Start();

        app.Browser.ClickLink("files/manual.pdf");

        app.Browser.Loaded.Should().Equal(Browser.BaseAddress + "files/manual.pdf");
        app.FailedLinks.Should().BeEmpty();
    }

    [Test]
    [Arguments("order?OrderId=many", true, typeof(NavigationResult.InvalidParameters))]
    [Arguments("nowhere", false, typeof(NavigationResult.UnknownRoute))]
    public async Task ClickLink_When_ItLeadsToNoPage_Then_TheAppShouldStayAndBeTold(string link, bool isIntercepted, Type result)
    {
        var app = await WebApp.Start();

        app.Browser.ClickLink(link, isIntercepted);

        app.Browser.History.Should().StartWith("[orders]");
        app.Browser.Loaded.Should().BeEmpty();
        app.FailedLinks.Should().ContainSingle().Which.Should().Match<(string Uri, NavigationResult? Result)>(x => x.Uri == link && x.Result!.GetType() == result);
    }

    [Test]
    [Arguments("order?OrderId=5", "[order?OrderId=5]", 0)]
    [Arguments("workspace;order?OrderId=5", "[workspace]", 0)]
    [Arguments("order?OrderId=many", "[orders]", 1)]
    [Arguments("nowhere", "[orders]", 1)]
    [Arguments("?campaign=1", "[orders]", 0)]
    public async Task RestoreAsync_When_TheAppIsOpenedWithALink_Then_ItsPagesShouldBeShown(string address, string pages, int failures)
    {
        var app = await WebApp.Start(address);

        app.Pages.Should().Be(pages);
        app.FailedLinks.Should().HaveCount(failures);
        app.Browser.History.Should().Be(failures == 0 && address[0] != '?' ? $"[{address}]" : "[orders]");
    }

    [Test]
    public async Task RestoreAsync_When_TheTabIsReloaded_Then_TheHistoryShouldGoOn()
    {
        var app = await WebApp.Start();
        await app.Open(1, 2);
        app.Browser.Go(-1);
        app.Page<OrderViewModel>().Note = "typed";

        var reloaded = await app.Reload();

        reloaded.Pages.Should().Be("orders [order?OrderId=1] order?OrderId=2");
        reloaded.Page<OrderViewModel>().Note.Should().Be("typed");
        reloaded.Browser.Go(1);
        reloaded.Pages.Should().Be("orders order?OrderId=1 [order?OrderId=2]");
        reloaded.Browser.Go(-2);
        reloaded.Pages.Should().Be("[orders] order?OrderId=1 order?OrderId=2");
        reloaded.Browser.History.Should().Be("[orders] order?OrderId=1 order?OrderId=2");
    }

    [Test]
    public async Task RestoreAsync_When_AnotherAddressIsPasted_Then_ItShouldComeAfterTheRestoredPages()
    {
        var app = await WebApp.Start();
        await app.Open(1);

        var pasted = await app.Reload("order?OrderId=7");

        pasted.Pages.Should().Be("orders order?OrderId=1 [order?OrderId=7]");
        pasted.Browser.History.Should().Be("orders order?OrderId=1 [order?OrderId=7]");
    }

    [Test]
    public async Task RestoreAsync_When_TheBrowserComesBackToAnotherEntry_Then_ItShouldBeShown()
    {
        var app = await WebApp.Start();
        await app.Open(1, 2);
        await app.Browser.HideAsync();
        app.Tab.Position = 0;

        var back = await WebApp.Start(tab: app.Tab);

        back.Pages.Should().Be("[orders] order?OrderId=1 order?OrderId=2");
    }

    [Test]
    public async Task RestoreAsync_When_TheStorageWasCleared_Then_TheAddressesShouldStillLead()
    {
        var app = await WebApp.Start();
        await app.Open(1, 2);
        app.Tab.SessionStorage.Clear();

        var reloaded = await WebApp.Start(tab: app.Tab);
        reloaded.Pages.Should().Be("[order?OrderId=2]");
        reloaded.Browser.Go(-1);

        reloaded.Pages.Should().Be("[order?OrderId=1]");
        reloaded.Browser.History.Should().Be("orders [order?OrderId=1] order?OrderId=2");
        reloaded.Browser.Go(1);
        reloaded.Pages.Should().Be("order?OrderId=1 [order?OrderId=2]");
    }

    [Test]
    public async Task RestoreAsync_When_ThereIsNoBrowserYet_Then_ThePageOfTheAddressShouldBeShown()
    {
        var app = new WebApp("order?OrderId=5");
        app.Browser.IsConnected = false;

        await app.History.RestoreAsync<OrdersViewModel>();
        await app.Open(6);

        app.Pages.Should().Be("order?OrderId=5 [order?OrderId=6]");
        app.Browser.History.Should().Be("[order?OrderId=5]");
        await app.History.DisposeAsync();
    }

    [Test]
    public async Task RestoreAsync_When_CalledTwice_Then_ItShouldThrow()
    {
        var app = await WebApp.Start();

        await app.Awaiting(x => x.History.RestoreAsync<OrdersViewModel>().AsTask()).Should().ThrowAsync<InvalidOperationException>();
    }

    [Test]
    public async Task ShowDialogAsync_Then_BackShouldCloseItAndTheAddressShouldStay()
    {
        var app = await WebApp.Start();
        await app.Open(1);

        app.Page<OrderViewModel>().DeleteCommand.Execute(null);
        var dialog = app.Navigator.CurrentPage!.Dialogs.Single();
        app.Browser.History.Should().Be("orders order?OrderId=1 [order?OrderId=1]");
        app.Browser.Scrolls.Should().Equal("restore", "top", "stay");
        app.Browser.Go(-1);

        dialog.IsClosed.Should().BeTrue();
        await WaitFor(() => app.Page<OrderViewModel>().Answer == "Closed without an answer");
        app.Pages.Should().Be("orders [order?OrderId=1]");

        // There is nothing in front of the page any more, although the browser still has the entry.
        app.Browser.Go(1);
        app.Pages.Should().Be("orders [order?OrderId=1]");
        app.Browser.History.Should().Be("orders [order?OrderId=1] order?OrderId=1");
    }

    [Test]
    public async Task CloseAsync_When_TheDialogHasSeveralPages_Then_AllItsEntriesShouldBeLeft()
    {
        var app = await WebApp.Start();
        await app.Open(1);
        app.Page<OrderViewModel>().DeleteCommand.Execute(null);
        var dialog = app.Navigator.CurrentPage!.Dialogs.Single();
        await dialog.Navigator.NavigateAsync<ConfirmDetailsViewModel>();
        app.Tab.Position.Should().Be(3);
        app.Browser.Scrolls.Should().EndWith("stay");

        app.Browser.Go(-1);
        dialog.Navigator.Current!.Id.Path.Should().BeNull();
        app.Browser.Go(1);
        dialog.Navigator.Current!.Id.ToString().Should().Be("confirm/details");
        await dialog.CloseAsync();

        app.Tab.Position.Should().Be(1);
    }

    [Test]
    public async Task ShowDialogAsync_When_TheTabIsReloaded_Then_TheDialogShouldBeOpenAndBackShouldCloseIt()
    {
        var app = await WebApp.Start();
        await app.Open(1);
        app.Page<OrderViewModel>().DeleteCommand.Execute(null);

        var reloaded = await app.Reload();
        reloaded.Navigator.CurrentPage!.Dialogs.Should().ContainSingle();
        reloaded.Browser.Go(-1);

        reloaded.Navigator.CurrentPage!.Dialogs.Should().BeEmpty();
        reloaded.Pages.Should().Be("orders [order?OrderId=1]");
    }

    [Test]
    public async Task NavigateForResultAsync_Then_CompletingShouldGoBackInTheBrowser()
    {
        var app = await WebApp.Start();
        await app.Open(1);
        app.Page<OrderViewModel>().PickColorCommand.Execute(null);
        app.Browser.Address.Should().Be("color?Current=Gray");

        app.Page<ColorViewModel>().PickCommand.Execute("Crimson");

        await WaitFor(() => app.Page<OrderViewModel>().Color == "Crimson");
        app.Browser.History.Should().Be("orders [order?OrderId=1] color?Current=Gray");
    }

    [Test]
    public async Task Go_When_ATabInThePageWasChanged_Then_TheInnermostVisiblePageShouldGoBack()
    {
        var app = await WebApp.Start();
        await app.Navigator.NavigateAsync<WorkspaceViewModel>();
        var workspace = app.Page<WorkspaceViewModel>();
        await workspace.First.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1));
        workspace.SelectedTab = 1;
        app.Browser.History.Should().Be("orders workspace;orders [workspace;order?OrderId=2001]");
        await workspace.Second.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(2002));

        app.Browser.Go(-1);
        app.Browser.Address.Should().Be("workspace;order?OrderId=2001");
        app.Browser.Go(-1);

        // The page of the other tab is out of sight, so the workspace is what goes.
        app.Pages.Should().Be("[orders] workspace");
        app.Browser.History.Should().StartWith("[orders]");
        app.Browser.Go(1);
        app.Pages.Should().Be("orders [workspace]");
    }

    [Test]
    public async Task HideAsync_Then_TheSessionShouldBeSaved()
    {
        var app = await WebApp.Start();
        app.Page<OrdersViewModel>().Filter = "typed";

        await app.Browser.HideAsync();

        app.Tab.SessionStorage["sundew-navigation"].Should().Contain("typed");
    }

    [Test]
    public async Task SaveAsync_When_TheStorageIsFull_Then_TheErrorShouldBeLoggedAndNavigationGoOn()
    {
        var app = await WebApp.Start();
        app.Browser.StorageError = new Microsoft.JSInterop.JSException("QuotaExceededError");

        await app.Open(1, 2);

        app.Browser.History.Should().Be("orders order?OrderId=1 [order?OrderId=2]");
        app.Errors.Should().NotBeEmpty().And.OnlyContain(x => x.Contains("could not be saved") && x.Contains("QuotaExceededError"));
    }

    [Test]
    public async Task DisposeAsync_Then_TheBrowserShouldNotBeFollowedAnyMore()
    {
        var app = await WebApp.Start();
        await app.Open(1);

        await app.History.DisposeAsync();
        app.Browser.Go(-1);
        await app.Open(2);

        app.Pages.Should().Be("orders order?OrderId=1 [order?OrderId=2]");
        app.Browser.History.Should().Be("[orders] order?OrderId=1");
    }

    [Test]
    [Arguments(BrowserStorage.Session)]
    [Arguments(BrowserStorage.Local)]
    public async Task BrowserNavigationStore_Then_TheSessionShouldBeInTheStorage(BrowserStorage storage)
    {
        var tab = new BrowserTab(Browser.BaseAddress);
        var store = new BrowserNavigationStore(new Browser(tab), storage, "key");

        await store.SaveAsync("text", default);

        (storage == BrowserStorage.Local ? tab.LocalStorage : tab.SessionStorage)["key"].Should().Be("text");
        (await store.LoadAsync(default)).Should().Be("text");
    }

    // A result comes to the code that awaits it on another thread.
    private static async Task WaitFor(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        condition().Should().BeTrue();
    }
}
