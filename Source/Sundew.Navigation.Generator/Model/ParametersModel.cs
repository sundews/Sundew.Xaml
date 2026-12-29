// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ParametersModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Model;

/// <summary>
/// A type that is written to and read from text as a whole, such as the parameters of a route.
/// </summary>
/// <param name="Type">The type.</param>
/// <param name="Members">The members.</param>
internal sealed record ParametersModel(TypeModel Type, EquatableArray<MemberModel> Members);
