// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationEntry.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using Sundew.Base.Identification;

/// <summary>
/// One item of the history.
/// </summary>
/// <param name="Key">The key, which is unique in the session.</param>
/// <param name="Id">The route, its parameters (<see cref="Sundew.Base.Identification.Id.Arguments"/>) and the state (<see cref="Sundew.Base.Identification.Id.Fragment"/>) captured when the entry was last left.</param>
/// <param name="ResultRequest">What this entry has opened for a result and still waits for.</param>
public sealed record NavigationEntry(InstanceId Key, Id Id, ResultRequest? ResultRequest = null);
