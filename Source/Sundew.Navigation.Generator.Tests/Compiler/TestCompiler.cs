// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestCompiler.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.Compiler;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Compiles code with the generator and the analyzer, as the SDK does.
/// </summary>
public static class TestCompiler
{
    private const string UnreadParameter = "CS9113";
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.CSharp12);

    // The tests have generated routes of their own, which must not count as a referenced assembly.
    private static readonly IReadOnlyList<MetadataReference> References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Where(x => !Path.GetFileName(x).StartsWith("Sundew.Navigation.Generator", StringComparison.Ordinal))
        .Select(x => (MetadataReference)MetadataReference.CreateFromFile(x))
        .ToList();

    public static CSharpCompilation CreateCompilation(string source, string assemblyName = "TestApp", params MetadataReference[] references)
    {
        return CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText("global using System; global using System.Collections.Generic; global using System.Threading; global using System.Threading.Tasks; global using Sundew.Navigation; global using Sundew.Base.Identification;", ParseOptions), CSharpSyntaxTree.ParseText(source, ParseOptions, "Source.cs")],
            References.Concat(references),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    }

    public static GeneratorDriver CreateDriver(params ProjectFile[] files)
    {
        return CSharpGeneratorDriver.Create([new NavigationGenerator().AsSourceGenerator()], files, ParseOptions, new ProjectOptions(), driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, true));
    }

    /// <summary>
    /// Runs the generator, and fails if the result does not compile.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>The compilation with the generated code.</returns>
    public static Compilation Generate(Compilation compilation)
    {
        CreateDriver().RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        var problems = diagnostics.Concat(output.GetDiagnostics()).Where(x => x.Severity >= DiagnosticSeverity.Warning && x.Id != UnreadParameter).ToList();
        return problems.Count == 0 ? output : throw new InvalidOperationException(string.Join(Environment.NewLine, problems));
    }

    public static IReadOnlyDictionary<string, string> GetGeneratedFiles(Compilation compilation, params ProjectFile[] files)
    {
        return CreateDriver(files).RunGenerators(compilation).GetRunResult().Results.Single().GeneratedSources.ToDictionary(x => x.HintName, x => x.SourceText.ToString());
    }

    public static MemoryStream Emit(Compilation compilation)
    {
        var stream = new MemoryStream();
        var result = Generate(compilation).Emit(stream);
        stream.Position = 0;
        return result.Success ? stream : throw new InvalidOperationException(string.Join(Environment.NewLine, result.Diagnostics));
    }

    /// <summary>
    /// Runs the analyzer on the code together with what is generated for it.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>What the analyzer reports, and the errors of the compiler.</returns>
    public static async Task<(IReadOnlyList<Diagnostic> Reported, IReadOnlyList<Diagnostic> CompilerErrors)> Analyze(Compilation compilation)
    {
        CreateDriver().RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        var diagnostics = await output.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new NavigationAnalyzer())).GetAnalyzerDiagnosticsAsync();
        return (diagnostics.OrderBy(x => x.Location.SourceSpan.Start).ToList(), output.GetDiagnostics().Where(x => x.Severity == DiagnosticSeverity.Error).ToList());
    }
}
