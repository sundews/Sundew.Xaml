// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RazorFile.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Model;

/// <summary>
/// A .razor file.
/// </summary>
/// <param name="Folder">The folder in the project, with / between its parts.</param>
/// <param name="Name">The name without its extension, which is the name of the component.</param>
/// <param name="Namespace">The namespace the file names, or <c>null</c>.</param>
/// <param name="IsGeneric">Whether the component has type parameters.</param>
internal sealed record RazorFile(string Folder, string Name, string? Namespace, bool IsGeneric);
