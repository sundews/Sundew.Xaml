// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SnapshotTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests;

using System;
using System.IO;
using System.Linq;
using AwesomeAssertions;
using Sundew.Navigation.Generator.Tests.Compiler;

/// <summary>
/// Compares what is generated for a small app with the files in the Snapshots folder.
/// To accept a change, set the environment variable UPDATE_SNAPSHOTS to the path of that folder and run the tests.
/// </summary>
public class SnapshotTests
{
    private const string Source = """
        namespace Shop;

        [Route("orders")]
        public sealed class OrdersViewModel : IRoutable;

        [Route("order", View = typeof(OrderView), Caching = RouteCaching.KeepAlive)]
        public partial class OrderViewModel(OrderParameters parameters, IOrders orders, INavigationScope scope) : IRoutable<OrderParameters>
        {
            [Persist] public int SelectedTab { get; set; }

            [Persist] public string? Note { get; set; }

            [Persist] public OrderLinesViewModel Lines { get; } = new();
        }

        public sealed partial class OrderLinesViewModel
        {
            [Persist] public List<int> Selected { get; } = new();
        }

        [RouteParameters]
        public sealed partial record OrderParameters(int OrderId, bool ReadOnly = false);

        public interface IOrders;

        public sealed class OrderView;
        """;

    [Test]
    public void Run_When_AnAppHasRoutesParametersAndState_Then_TheFilesShouldBeTheOnesInTheRepository()
    {
        var files = TestCompiler.GetGeneratedFiles(TestCompiler.CreateCompilation(Source)).Where(x => x.Key != "Microsoft.CodeAnalysis.EmbeddedAttribute.cs").ToList();
        if (Environment.GetEnvironmentVariable("UPDATE_SNAPSHOTS") is { Length: > 0 } folder)
        {
            foreach (var (name, code) in files)
            {
                File.WriteAllText(Path.Combine(folder, name + ".txt"), code);
            }
        }

        TestCompiler.Generate(TestCompiler.CreateCompilation(Source));
        files.Select(x => x.Key).Should().BeEquivalentTo(
            "Shop.OrderViewModel.State.g.cs",
            "Shop.OrderLinesViewModel.State.g.cs",
            "Shop.OrderParameters.Parameters.g.cs",
            "Routes.g.cs",
            "GeneratedNavigationExtensions.g.cs");
        foreach (var (name, code) in files)
        {
            Normalize(code).Should().Be(Normalize(ReadSnapshot(name)), name);
        }
    }

    private static string ReadSnapshot(string name)
    {
        using var stream = typeof(SnapshotTests).Assembly.GetManifestResourceStream(name) ?? throw new FileNotFoundException($"There is no snapshot of {name}.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    // Git decides on the line ends in the working folder.
    private static string Normalize(string text) => text.Replace("\r\n", "\n").TrimStart('\uFEFF');
}
