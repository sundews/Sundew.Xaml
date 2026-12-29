// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IncrementalityTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests;

using System.Linq;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.Navigation.Generator.Tests.Compiler;

public class IncrementalityTests
{
    private const string Source = """
        [assembly: ViewsByConvention]

        [Route("order")]
        public partial class OrderViewModel(OrderParameters parameters) : IRoutable<OrderParameters>
        {
            [Persist] public int SelectedTab { get; set; }
        }

        [RouteParameters]
        public sealed partial record OrderParameters(int OrderId);

        public sealed class OrderView;
        """;

    [Test]
    public void Run_When_UnrelatedCodeChanges_Then_NothingShouldBeGeneratedAgain()
    {
        var compilation = TestCompiler.CreateCompilation(Source);
        var driver = TestCompiler.CreateDriver().RunGenerators(compilation);

        var result = driver.RunGenerators(compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("public class Unrelated;", (CSharpParseOptions)compilation.SyntaxTrees[0].Options))).GetRunResult().Results.Single();

        foreach (var step in new[] { NavigationGenerator.StateStep, NavigationGenerator.ParametersStep, NavigationGenerator.RouteStep, NavigationGenerator.ViewStep, NavigationGenerator.ReferencesStep })
        {
            result.TrackedSteps[step].SelectMany(x => x.Outputs).Should().NotBeEmpty(step).And.OnlyContain(x => x.Reason == IncrementalStepRunReason.Unchanged || x.Reason == IncrementalStepRunReason.Cached, step);
        }

        result.TrackedOutputSteps.SelectMany(x => x.Value).SelectMany(x => x.Outputs).Should().OnlyContain(x => x.Reason == IncrementalStepRunReason.Cached);
    }

    [Test]
    public void Run_When_ATypeInAnotherFileGetsState_Then_TheTypeThatHoldsItShouldChange()
    {
        const string holder = "public partial class A { [Persist] public B B { get; } = new(); }";
        var before = TestCompiler.CreateCompilation(holder + " public partial class B { }");
        var driver = TestCompiler.CreateDriver().RunGenerators(before);
        driver.GetRunResult().Results.Single().GeneratedSources.Single(x => x.HintName == "A.State.g.cs").SourceText.ToString().Should().NotContain("RestoreChild");

        driver = driver.RunGenerators(before.AddSyntaxTrees(CSharpSyntaxTree.ParseText("public partial class B { [Sundew.Navigation.Persist] public int C { get; set; } }", (CSharpParseOptions)before.SyntaxTrees[0].Options)));

        driver.GetRunResult().Results.Single().GeneratedSources.Single(x => x.HintName == "A.State.g.cs").SourceText.ToString().Should().Contain("RestoreChild");
    }
}
