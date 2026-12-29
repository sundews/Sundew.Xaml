// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PersistAttribute.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;

/// <summary>
/// Keeps a property or a field in the history, by implementing <see cref="IStateContributor"/> for the partial class it is in.
/// The name of the member is part of the saved state: after renaming it, older state no longer reaches it.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class PersistAttribute : Attribute
{
}
