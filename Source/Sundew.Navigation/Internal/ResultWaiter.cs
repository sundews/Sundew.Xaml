// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ResultWaiter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

/// <summary>
/// Holds the task a page awaits for a result.
/// </summary>
internal abstract class ResultWaiter
{
    public abstract void Cancel();
}
