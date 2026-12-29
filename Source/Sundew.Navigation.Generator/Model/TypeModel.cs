// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TypeModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Model;

/// <summary>
/// A type that gets another partial declaration.
/// </summary>
/// <param name="Namespace">The namespace, empty for the global one.</param>
/// <param name="Declarations">The declarations of the type and the types that contain it, the outermost first.</param>
/// <param name="FullName">The fully qualified name.</param>
/// <param name="HintName">The name of the generated file without its extension.</param>
internal sealed record TypeModel(string Namespace, EquatableArray<string> Declarations, string FullName, string HintName);
