// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ResultRequest.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using Sundew.Base.Identification;

/// <summary>
/// Tells what was opened for a result.
/// </summary>
/// <param name="EntryKey">The key of the entry that gives the result.</param>
/// <param name="Id">The route and the parameters that were opened.</param>
public sealed record ResultRequest(InstanceId EntryKey, Id Id);
