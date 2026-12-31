// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ComponentViewTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests;

using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.Navigation.Generator.Tests.Compiler;

/// <summary>
/// Views that are Blazor components. The type of a .razor file is made by another generator, so it is missing in what this one sees.
/// </summary>
public class ComponentViewTests
{
    private const string ByConvention = """
        [assembly: ViewsByConvention]

        [Route("order")]
        public partial class OrderViewModel : IRoutable;
        """;

    [Test]
    [Arguments("Pages\\OrderView.razor", "<p/>", null, "global::Shop.Web.Pages.OrderView")]
    [Arguments("OrderView.razor", "<p/>", null, "global::Shop.Web.OrderView")]
    [Arguments("1st-pages\\OrderView.razor", "<p/>", null, "global::Shop.Web._1st_pages.OrderView")]
    [Arguments("Pages\\OrderView.razor", "@using System\n@namespace Other.Views\n<p/>", null, "global::Other.Views.OrderView")]
    [Arguments("..\\Shared\\OrderView.razor", "<p/>", "Linked/OrderView.razor", "global::Shop.Web.Linked.OrderView")]
    public void Generate_When_TheViewIsARazorFile_Then_ItsTypeShouldBeRendered(string path, string text, string? pathInProject, string expected)
    {
        var views = GetRoutes(ByConvention, new ProjectFile(ProjectOptions.Folder + path, text, pathInProject));

        views.Should().Contain($"tree.OpenComponent<{expected}>(0)").And.Contain("tree.AddComponentParameter(1, \"ViewModel\", viewModel)");
    }

    [Test]
    public void Generate_When_AnImportsFileHasANamespace_Then_TheNearestOneShouldCount()
    {
        var views = GetRoutes(
            ByConvention,
            new ProjectFile(ProjectOptions.Folder + "_Imports.razor", "@namespace Outer"),
            new ProjectFile(ProjectOptions.Folder + "Pages\\_Imports.razor", "@using System\r\n@namespace Inner"),
            new ProjectFile(ProjectOptions.Folder + "PagesOfOthers\\_Imports.razor", "@namespace Wrong"),
            new ProjectFile(ProjectOptions.Folder + "Pages\\Orders\\OrderView.razor", "<p/>"));

        views.Should().Contain("OpenComponent<global::Inner.Orders.OrderView>");
    }

    [Test]
    public void Generate_When_TheRazorFileHasCodeBehind_Then_ItShouldCountOnce()
    {
        // The base class is named in the .razor file, so this does not look like a component yet.
        var views = GetRoutes(ByConvention + " namespace Shop.Web.Pages { public partial class OrderView; }", new ProjectFile(ProjectOptions.Folder + "Pages\\OrderView.razor", "@inherits X"));

        views.Should().Contain("OpenComponent<global::Shop.Web.Pages.OrderView>").And.NotContain("new global::Shop");
    }

    [Test]
    public void Generate_When_TwoRazorFilesFit_Then_NeitherShouldBeTaken()
    {
        var views = GetRoutes(ByConvention, new ProjectFile(ProjectOptions.Folder + "A\\OrderView.razor", "<p/>"), new ProjectFile(ProjectOptions.Folder + "B\\OrderView.razor", "<p/>"));

        views.Should().NotContain("AddView<");
    }

    [Test]
    public void Generate_When_TheRazorComponentIsGeneric_Then_ItShouldNotBeTaken()
    {
        GetRoutes(ByConvention, new ProjectFile(ProjectOptions.Folder + "OrderView.razor", "@typeparam T\n<p/>")).Should().NotContain("AddView<");
    }

    [Test]
    [Arguments("OrderPage", "global::Shop.Web.B.OrderPage", "B")]
    [Arguments("A.OrderPage", "global::Shop.Web.A.OrderPage", "A", "B")]
    [Arguments("OrderPage", null, "A", "B")]
    public void Generate_When_TheRouteNamesARazorFile_Then_ItShouldBeRendered(string view, string? expected, params string[] folders)
    {
        var views = GetRoutes($"[Route(\"order\", View = typeof({view}))] public partial class OrderViewModel : IRoutable;", folders.Select(x => new ProjectFile(ProjectOptions.Folder + x + "\\OrderPage.razor", "<p/>")).ToArray());

        if (expected == null)
        {
            views.Should().NotContain("AddView<");
        }
        else
        {
            views.Should().Contain($"OpenComponent<{expected}>");
        }
    }

    [Test]
    public void Generate_When_AComponentIsWrittenInCSharp_Then_ItShouldCompile()
    {
        var output = TestCompiler.Generate(TestCompiler.CreateCompilation("""
            [Route("order", View = typeof(OrderPage))]
            public partial class OrderViewModel : IRoutable;

            public abstract class View<T> : Microsoft.AspNetCore.Components.ComponentBase
            {
                [Microsoft.AspNetCore.Components.Parameter] public T? ViewModel { get; set; }
            }

            public class OrderPage(string service) : View<OrderViewModel>
            {
                public string Service => service;
            }
            """));

        output.SyntaxTrees.Select(x => x.ToString()).Should().ContainSingle(x => x.Contains("OpenComponent<global::OrderPage>"));
    }

    [Test]
    [Arguments("public int ViewModel { get; set; }")]
    [Arguments("[Microsoft.AspNetCore.Components.Parameter] public int Model { get; set; }")]
    public async Task Analyze_When_AComponentDoesNotTakeTheViewModel_Then_ItShouldBeReported(string property)
    {
        var (reported, _) = await TestCompiler.Analyze(TestCompiler.CreateCompilation($"[Route(\"a\", View = typeof(V))] public class A : IRoutable; public class V : Microsoft.AspNetCore.Components.ComponentBase {{ {property} }}"));

        reported.Should().ContainSingle().Which.GetMessage().Should().Contain("The view 'V' cannot be created: it has no [Parameter] named ViewModel");
    }

    [Test]
    public async Task Analyze_When_TheWrongComponentIsInGeneratedCode_Then_TheViewModelShouldBeMarked()
    {
        var compilation = TestCompiler.CreateCompilation(ByConvention);
        var razorOutput = CSharpSyntaxTree.ParseText("// <auto-generated/>\npublic class OrderView : Microsoft.AspNetCore.Components.ComponentBase;", (CSharpParseOptions)compilation.SyntaxTrees[0].Options, "OrderView_razor.g.cs");

        var (reported, _) = await TestCompiler.Analyze(compilation.AddSyntaxTrees(razorOutput));

        reported.Should().ContainSingle(x => x.Id == "SNV0012").Which.Location.SourceTree!.FilePath.Should().Be("Source.cs");
    }

    [Test]
    public void Run_When_ARazorFileChangesInside_Then_NothingShouldBeGeneratedAgain()
    {
        var before = new ProjectFile(ProjectOptions.Folder + "OrderView.razor", "<p/>");
        var compilation = TestCompiler.CreateCompilation(ByConvention);
        var driver = TestCompiler.CreateDriver(before).RunGenerators(compilation);

        var result = driver.ReplaceAdditionalText(before, new ProjectFile(before.Path, "<b/>")).RunGenerators(compilation).GetRunResult().Results.Single();

        result.TrackedSteps[NavigationGenerator.RazorStep].SelectMany(x => x.Outputs).Should().NotBeEmpty().And.OnlyContain(x => x.Reason == IncrementalStepRunReason.Unchanged || x.Reason == IncrementalStepRunReason.Cached);
        result.TrackedOutputSteps.SelectMany(x => x.Value).SelectMany(x => x.Outputs).Should().OnlyContain(x => x.Reason == IncrementalStepRunReason.Cached);
    }

    private static string GetRoutes(string source, params ProjectFile[] files)
    {
        return TestCompiler.GetGeneratedFiles(TestCompiler.CreateCompilation(source), files)["Routes.g.cs"];
    }
}
