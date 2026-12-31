// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProjectFile.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.Compiler;

using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

/// <summary>
/// A file that is not C#, as a .razor file is to the compiler.
/// </summary>
/// <param name="path">The path on the disk.</param>
/// <param name="text">The text.</param>
/// <param name="pathInProject">The path in the project if the SDK tells it.</param>
public sealed class ProjectFile(string path, string text, string? pathInProject = null) : AdditionalText
{
    public override string Path { get; } = path;

    public string? PathInProject { get; } = pathInProject;

    public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(text);
}
