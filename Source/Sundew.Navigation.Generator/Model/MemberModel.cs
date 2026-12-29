// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MemberModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Model;

/// <summary>
/// A member that is written and read.
/// </summary>
/// <param name="Name">The name, which is also the name in the text.</param>
/// <param name="Value">How it is written and read.</param>
/// <param name="CanSet">Whether it can be set.</param>
/// <param name="ParameterName">The constructor parameter that sets it, or <c>null</c> if it is set by an initializer.</param>
internal sealed record MemberModel(string Name, ValueModel Value, bool CanSet, string? ParameterName = null);
