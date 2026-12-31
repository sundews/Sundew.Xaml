// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RazorReader.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Sundew.Navigation.Generator.Model;

/// <summary>
/// Finds the types of .razor files. Another generator makes them, and one generator does not see what another has made, so their names are worked out from the files.
/// </summary>
internal static class RazorReader
{
    private const string Extension = ".razor";
    private const string ImportsName = "_Imports";
    private static readonly Regex NamespaceRegex = new(@"^\s*@namespace\s+([\w.]+)", RegexOptions.Multiline | RegexOptions.CultureInvariant);
    private static readonly Regex TypeParameterRegex = new(@"^\s*@typeparam\s", RegexOptions.Multiline | RegexOptions.CultureInvariant);

    /// <summary>
    /// Determines whether a file is a .razor file.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns><c>true</c>, if it is.</returns>
    public static bool IsRazor(AdditionalText file)
    {
        return file.Path.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Reads a file.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="options">The options, which know where the file is in the project.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What counts in it.</returns>
    public static RazorFile Read(AdditionalText file, AnalyzerConfigOptionsProvider options, CancellationToken cancellationToken)
    {
        var path = GetPathInProject(file, options).Replace('\\', '/');
        var folderEnd = path.LastIndexOf('/');
        var text = file.GetText(cancellationToken)?.ToString() ?? string.Empty;
        var match = NamespaceRegex.Match(text);
        return new RazorFile(
            folderEnd < 0 ? string.Empty : path.Substring(0, folderEnd),
            Path.GetFileNameWithoutExtension(path),
            match.Success ? match.Groups[1].Value : null,
            TypeParameterRegex.IsMatch(text));
    }

    /// <summary>
    /// Gets the components.
    /// </summary>
    /// <param name="files">The files.</param>
    /// <param name="rootNamespace">The root namespace of the project.</param>
    /// <returns>The components that can be created.</returns>
    public static ImmutableArray<RazorComponent> GetComponents(ImmutableArray<RazorFile> files, string rootNamespace)
    {
        var imports = files.Where(x => x is { Name: ImportsName, Namespace: not null }).ToList();
        return files.Where(x => x is { Name: not ImportsName, IsGeneric: false })
            .Select(x => new RazorComponent(x.Name, $"global::{GetNamespace(x, imports, rootNamespace)}.{x.Name}"))
            .ToImmutableArray();
    }

    /// <summary>
    /// Gets the root namespace of the project.
    /// </summary>
    /// <param name="options">The options.</param>
    /// <returns>The namespace.</returns>
    public static string GetRootNamespace(AnalyzerConfigOptionsProvider options)
    {
        return options.GlobalOptions.TryGetValue("build_property.RootNamespace", out var rootNamespace) && rootNamespace.Length > 0 ? rootNamespace : "ASP";
    }

    private static string GetPathInProject(AdditionalText file, AnalyzerConfigOptionsProvider options)
    {
        // The Razor SDK says where a file is in the project, also when it is linked from somewhere else.
        if (options.GetOptions(file).TryGetValue("build_metadata.AdditionalFiles.TargetPath", out var encodedPath) && encodedPath.Length > 0)
        {
            try
            {
                return Encoding.UTF8.GetString(Convert.FromBase64String(encodedPath));
            }
            catch (FormatException)
            {
                return encodedPath;
            }
        }

        return options.GlobalOptions.TryGetValue("build_property.ProjectDir", out var projectFolder) && projectFolder.Length > 0 && file.Path.StartsWith(projectFolder, StringComparison.OrdinalIgnoreCase)
            ? file.Path.Substring(projectFolder.Length).TrimStart('\\', '/')
            : Path.GetFileName(file.Path);
    }

    private static string GetNamespace(RazorFile file, IReadOnlyList<RazorFile> imports, string rootNamespace)
    {
        if (file.Namespace != null)
        {
            return file.Namespace;
        }

        // The nearest imports file counts, and the folders below it are added.
        var nearest = imports.Where(x => IsIn(file.Folder, x.Folder)).OrderByDescending(x => x.Folder.Length).FirstOrDefault();
        var remaining = file.Folder.Substring(nearest?.Folder.Length ?? 0);
        return string.Join(".", new[] { nearest?.Namespace ?? rootNamespace }.Concat(remaining.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries).Select(ToIdentifier)));
    }

    private static bool IsIn(string folder, string parent)
    {
        return parent.Length == 0 || folder == parent || folder.StartsWith(parent + "/", StringComparison.Ordinal);
    }

    private static string ToIdentifier(string folder)
    {
        var identifier = new string(folder.Select(x => SyntaxFacts.IsIdentifierPartCharacter(x) ? x : '_').ToArray());
        return SyntaxFacts.IsIdentifierStartCharacter(identifier[0]) ? identifier : "_" + identifier;
    }
}
