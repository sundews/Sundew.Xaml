// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Completion{TResult}.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System;
using Sundew.Base.Identification;

internal sealed class Completion<TResult>(TResult result) : Completion
    where TResult : IValueIdentifiable<TResult>
{
    public override void EnsureFits(ResultWaiter? waiter)
    {
        if (waiter is not (null or ResultWaiter<TResult>))
        {
            throw new InvalidOperationException($"A result of the type {typeof(TResult)} was given, but the page that waits for a result expects another type.");
        }
    }

    public override void Deliver(ResultWaiter? waiter, ResultRequest request, object viewModel)
    {
        if (waiter is ResultWaiter<TResult> resultWaiter)
        {
            resultWaiter.Complete(result);
        }
        else if (viewModel is IResultReceiver<TResult> resultReceiver)
        {
            resultReceiver.OnResult(request, result);
        }
    }
}
