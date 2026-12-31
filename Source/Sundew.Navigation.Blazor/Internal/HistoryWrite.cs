// --------------------------------------------------------------------------------------------------------------------
// <copyright file="HistoryWrite.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Internal;

/// <summary>
/// How an address is written.
/// </summary>
internal enum HistoryWrite
{
    /// <summary>It is there already.</summary>
    None,

    /// <summary>It is added after the current one.</summary>
    Push,

    /// <summary>It takes the place of the current one.</summary>
    Replace,
}
