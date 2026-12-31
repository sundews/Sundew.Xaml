// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationHostTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Development.Tests;

using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Sundew.Navigation;
using Sundew.Navigation.Blazor.Internal;
using Sundew.Xaml.Development.Navigation;
using TUnit.Core;
using NavigationOptions = Sundew.Navigation.NavigationOptions;

public sealed class NavigationHostTests : IDisposable
{
    private readonly BunitContext context = new();
    private readonly BunitJSModuleInterop module;
    private NavigationSession session = null!;

    public NavigationHostTests()
    {
        this.context.JSInterop.Mode = JSRuntimeMode.Loose;
        this.module = this.context.JSInterop.SetupModule("./_content/Sundew.Navigation.Blazor/navigation.js");
        this.module.Mode = JSRuntimeMode.Loose;
        this.module.SetupModule("showDialog", _ => true).Mode = JSRuntimeMode.Loose;
    }

    public void Dispose() => this.context.DisposeAsync().AsTask().GetAwaiter().GetResult();

    [Test]
    public async Task Navigate_Then_ThePageShouldBeShownWithTheTransitionInItsDirection()
    {
        var host = await this.Show();
        host.Find(".sundew-navigation-page").ClassList.Should().Equal("sundew-navigation-page");

        await this.Open(host, 1);
        host.Find("h1").TextContent.Should().Be("Order 1");
        host.FindAll(".sundew-navigation-page").Should().ContainSingle().Which.ClassList.Should().Equal("sundew-navigation-page", "sundew-fade", "sundew-forward");

        await host.InvokeAsync(async () => await this.session.GoBackAsync());
        host.Find("h1").TextContent.Should().Be("Orders");
        host.Find(".sundew-navigation-page").ClassList.Should().Contain("sundew-back");

        await host.InvokeAsync(async () => await this.session.Navigator.NavigateAsync<OrdersViewModel>(NavigationOptions.ReplaceCurrent));
        host.Find(".sundew-navigation-page").ClassList.Should().Contain("sundew-replace");
    }

    [Test]
    public async Task Navigate_When_BothPagesHaveTheSameView_Then_AnotherComponentShouldShowIt()
    {
        var host = await this.Show();
        await this.Open(host, 1);
        var first = host.FindComponents<Tester.Views.OrderView>().Single().Instance;

        await this.Open(host, 2);

        host.FindComponents<Tester.Views.OrderView>().Single().Instance.Should().NotBeSameAs(first);
        host.Find("h1").TextContent.Should().Be("Order 2");
    }

    [Test]
    public async Task Navigate_Then_TheKeyboardShouldGoToTheNewPageButNotToTheFirst()
    {
        var host = await this.Show();
        this.module.Invocations["focusPage"].Should().BeEmpty();

        await this.Open(host, 1);

        this.module.Invocations["focusPage"].Should().ContainSingle();
    }

    [Test]
    public async Task Navigate_When_TheTransitionIsNull_Then_ThePageShouldHaveNoClassForIt()
    {
        var host = await this.Show(x => x.Add(y => y.Transition, null).AddUnmatched("class", "shop").AddUnmatched("id", "host"));

        await this.Open(host, 1);

        host.Find(".sundew-navigation-page").ClassList.Should().Equal("sundew-navigation-page");
        host.Find("#host").ClassList.Should().Equal("sundew-navigation-host", "shop");
    }

    [Test]
    public async Task Navigate_When_OnAnotherThread_Then_ThePageShouldBeShown()
    {
        var host = await this.Show();

        await Task.Run(async () => await this.session.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1)));

        host.WaitForAssertion(() => host.Find("h1").TextContent.Should().Be("Order 1"));
    }

    [Test]
    public async Task Navigate_When_ThereIsNoView_Then_ItShouldThrowAndTheTemplateShouldHelp()
    {
        var host = await this.Show();
        var navigating = () => host.InvokeAsync(async () => await this.session.Navigator.NavigateAsync<PlainViewModel>());
        (await navigating.Should().ThrowAsync<InvalidOperationException>()).WithMessage("There is no view for*PlainViewModel*");

        host.Render(x => x.Add(y => y.ViewTemplate, viewModel => builder => builder.AddContent(0, "Template of " + ((PlainViewModel)viewModel).Text)));
        await navigating();

        host.Markup.Should().Contain("Template of plain");
    }

    [Test]
    public async Task Navigate_When_TheViewIsAComponentOfTheApp_Then_ItShouldThrow()
    {
        var host = await this.Show(configure: x => x.AddView<PlainViewModel>(_ => new PlainView()));

        var navigating = () => host.InvokeAsync(async () => await this.session.Navigator.NavigateAsync<PlainViewModel>());

        (await navigating.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*AddComponent*");
    }

    [Test]
    public async Task AddComponent_Then_TheViewShouldFollowItsViewModelAsLongAsItIsShown()
    {
        var host = await this.Show(configure: x => x.AddComponent<PlainViewModel, PlainView>());
        await host.InvokeAsync(async () => await this.session.Navigator.NavigateAsync<PlainViewModel>());
        var viewModel = (PlainViewModel)this.session.Navigator.CurrentPage!.ViewModel;
        host.Markup.Should().Contain("View of plain");

        await Task.Run(() => viewModel.Text = "changed");
        host.WaitForAssertion(() => host.Markup.Should().Contain("View of changed"));
        await this.Open(host, 1);

        viewModel.IsObserved.Should().BeFalse();
    }

    [Test]
    public async Task Host_When_ItsPageHasAnotherNavigator_Then_BothPagesShouldBeShown()
    {
        var host = await this.Show();

        await host.InvokeAsync(async () => await this.session.Navigator.NavigateAsync<WorkspaceViewModel>());

        host.WaitForAssertion(() => host.FindAll("h1").Select(x => x.TextContent).Should().Equal("Workspace", "Orders", "Order 2001"));
    }

    [Test]
    public async Task Host_When_ItGetsAnotherNavigator_Then_ItShouldLetGoOfTheFirst()
    {
        var host = await this.Show();
        var page = this.session.Navigator.CurrentPage!;
        page.Host.Should().Be(host.Instance);

        var other = CreateSession(null);
        await other.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(9));
        host.Render(x => x.Add(y => y.Navigator, other.Navigator));
        await this.session.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(1));

        page.Host.Should().BeNull();
        host.Find("h1").TextContent.Should().Be("Order 9");
    }

    [Test]
    public async Task Host_When_ItIsGone_Then_ItShouldLetGoOfThePage()
    {
        await this.Show();
        var page = this.session.Navigator.CurrentPage!;

        await this.context.DisposeComponentsAsync();

        page.Host.Should().BeNull();
    }

    [Test]
    public async Task ShowDialogAsync_Then_ItsPageShouldBeInADialogUntilItIsCompleted()
    {
        var host = await this.Show();
        await this.Open(host, 1);

        await host.Find(".delete").ClickAsync(new());
        host.Find("dialog h2").TextContent.Should().Be("Delete order 1?");
        this.module.Invocations["showDialog"].Should().ContainSingle();
        host.Find("dialog .more").Click();
        host.Find("dialog h2").TextContent.Should().Be("Details");
        host.Find("dialog .details-back").Click();
        host.Find("dialog .yes").Click();

        host.WaitForAssertion(() => host.FindAll("dialog").Should().BeEmpty());
        host.WaitForAssertion(() => host.Find(".answer").TextContent.Should().Be("Yes"));
    }

    [Test]
    public async Task DialogContainer_When_TheBrowserAsks_Then_ItShouldGoBackOrClose()
    {
        var host = await this.Show();
        await this.Open(host, 1);
        host.Find(".delete").Click();
        host.Find("dialog .more").Click();
        var container = host.FindComponent<DialogContainer>().Instance;

        await container.GoBackAsync();
        host.Find("dialog h2").TextContent.Should().Be("Delete order 1?");
        await container.CloseAsync();

        host.WaitForAssertion(() => host.FindAll("dialog").Should().BeEmpty());
    }

    [Test]
    public async Task ShowDialogAsync_When_ItsPageIsLeftAndShownAgain_Then_TheDialogShouldGoAndComeWithIt()
    {
        var host = await this.Show();
        await this.Open(host, 1);
        host.Find(".delete").Click();

        var page = this.session.Navigator.CurrentPage!;
        page.Host = null;
        host.WaitForAssertion(() => host.FindAll("dialog").Should().BeEmpty());
        page.Host = host.Instance;

        host.WaitForAssertion(() => host.FindAll("dialog").Should().ContainSingle());
    }

    private static NavigationSession CreateSession(Func<NavigationBuilder, NavigationBuilder>? configure)
    {
        var builder = NavigationBuilder.Create(new ServiceProvider())
            .AddGeneratedRoutes()
            .AddGeneratedViews()
            .AddRoute("plain", static (_, _) => new PlainViewModel())
            .WithDialogPresenter(new OverlayDialogPresenter());
        return (configure?.Invoke(builder) ?? builder).Build();
    }

    private async Task<IRenderedComponent<NavigationHost>> Show(Action<ComponentParameterCollectionBuilder<NavigationHost>>? parameters = null, Func<NavigationBuilder, NavigationBuilder>? configure = null)
    {
        this.session = CreateSession(configure);
        await this.session.RestoreAsync<OrdersViewModel>();
        return this.context.Render<NavigationHost>(x =>
        {
            x.Add(y => y.Navigator, this.session.Navigator);
            parameters?.Invoke(x);
        });
    }

    private async Task Open(IRenderedComponent<NavigationHost> host, int orderId)
    {
        await host.InvokeAsync(async () => await this.session.Navigator.NavigateAsync<OrderViewModel, OrderParameters>(new OrderParameters(orderId)));
    }
}
