// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StateModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Model;

/// <summary>
/// A type with persisted members.
/// </summary>
/// <param name="Type">The type.</param>
/// <param name="Members">The members.</param>
/// <param name="Modifier">The modifier of the generated methods with a trailing space: <c>virtual</c>, <c>override</c> or nothing.</param>
/// <param name="CallsBase">Whether the base type has state of its own.</param>
internal sealed record StateModel(TypeModel Type, EquatableArray<MemberModel> Members, string Modifier, bool CallsBase);
