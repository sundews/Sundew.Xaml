// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Completion.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

/// <summary>
/// A result on its way to the page that waits for it.
/// </summary>
internal abstract class Completion
{
    public abstract void EnsureFits(ResultWaiter? waiter);

    public abstract void Deliver(ResultWaiter? waiter, ResultRequest request, object viewModel);
}
