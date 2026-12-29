// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SeveralAssembliesTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests;

using System;
using System.IO;
using System.Linq;
using System.Runtime.Loader;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Sundew.Navigation.Generator.Tests.Compiler;

/// <summary>
/// An app often has its view models in a library of their own, and its views in one per UI framework.
/// </summary>
public class SeveralAssembliesTests
{
    private const string ViewModels = """
        [assembly: System.Runtime.CompilerServices.InternalsVisibleTo("App")]

        namespace Shop.ViewModels;

        [Route("orders")]
        public sealed class OrdersViewModel : IRoutable;

        [Route("order")]
        public sealed partial class OrderViewModel(OrderParameters parameters) : ShopViewModel, IRoutable<OrderParameters>
        {
            public OrderParameters Parameters { get; } = parameters;
        }

        [Route("internal")]
        internal sealed class InternalViewModel : IRoutable;

        [RouteParameters]
        public sealed partial record OrderParameters(int OrderId, string Tab = "lines");

        public abstract partial class ShopViewModel
        {
            [Persist] public int Scroll { get; set; }
        }
        """;

    private const string App = """
        [assembly: ViewsByConvention]

        namespace Shop.App;

        using Shop.ViewModels;

        [Route("about", View = typeof(AboutPage))]
        public sealed partial class AboutViewModel(OrderParameters parameters) : ShopViewModel, IRoutable<OrderParameters>
        {
            [Persist] public int Tab { get; set; }
        }

        public sealed class AboutPage;

        public sealed class OrderView;

        public sealed class OrdersView;

        public sealed class InternalView;

        public static class Program
        {
            public static NavigationSession Start(IServiceProvider services) => NavigationBuilder.Create(services).AddGeneratedRoutes().AddGeneratedViews().Build();
        }
        """;

    [Test]
    public async Task Start_When_ViewModelsAreInAnotherAssembly_Then_TheirRoutesAndViewsShouldBeThere()
    {
        var library = TestCompiler.Emit(TestCompiler.CreateCompilation(ViewModels, "Shop.ViewModels"));
        var app = TestCompiler.Emit(TestCompiler.CreateCompilation(App, "App", MetadataReference.CreateFromImage(library.ToArray())));
        var context = new AssemblyLoadContext(null, true);
        context.LoadFromStream(library);
        var start = context.LoadFromStream(app).GetType("Shop.App.Program")!.GetMethod("Start")!.CreateDelegate<Func<IServiceProvider, NavigationSession>>();
        var navigator = start(new App.Services()).Navigator;

        foreach (var (link, view) in new[] { ("orders", "OrdersView"), ("order?OrderId=1", "OrderView"), ("internal", "InternalView"), ("about?OrderId=1", "AboutPage") })
        {
            var result = await navigator.NavigateAsync(Sundew.Base.Identification.IdRoute.Parse(link, null));

            result.Should().BeOfType<NavigationResult.Navigated>(link);
            navigator.CurrentPage!.CreateView()!.GetType().Name.Should().Be(view);
        }

        navigator.BackStack.Select(x => x.Id.ToString()).Should().Equal("orders", "order?OrderId=1#Scroll=0", "internal");
        context.Unload();
    }

    [Test]
    public async Task Analyze_When_AReferencedViewModelIsNotAccessible_Then_ItShouldBeLeftToItsAssembly()
    {
        var library = TestCompiler.Emit(TestCompiler.CreateCompilation(ViewModels.Replace("InternalsVisibleTo(\"App\")", "InternalsVisibleTo(\"Other\")"), "Shop.ViewModels"));
        var app = TestCompiler.CreateCompilation(App.Replace("public sealed class InternalView;", string.Empty), "App", MetadataReference.CreateFromImage(library.ToArray()));

        var (reported, compilerErrors) = await TestCompiler.Analyze(app);

        reported.Should().BeEmpty();
        compilerErrors.Should().BeEmpty();
        TestCompiler.GetGeneratedFiles(app)["Routes.g.cs"].Should().NotContain("InternalViewModel");
    }

    [Test]
    public async Task Analyze_When_AReferencedViewModelHasNoView_Then_ItShouldBeReportedAtTheAttribute()
    {
        var library = TestCompiler.Emit(TestCompiler.CreateCompilation(ViewModels, "Shop.ViewModels"));

        var (reported, _) = await TestCompiler.Analyze(TestCompiler.CreateCompilation(App.Replace("class OrderView;", "class OtherView;"), "App", MetadataReference.CreateFromImage(library.ToArray())));

        reported.Should().ContainSingle().Which.ToString().Should().Contain("Source.cs(1,").And.Contain("SNV0013").And.Contain("'OrderViewModel'").And.Contain("'OrderView'");
    }
}
