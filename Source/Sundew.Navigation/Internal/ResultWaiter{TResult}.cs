// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ResultWaiter{TResult}.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System.Threading.Tasks;

internal sealed class ResultWaiter<TResult> : ResultWaiter
{
    private readonly TaskCompletionSource<NavigationResult<TResult>> taskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<NavigationResult<TResult>> Task => this.taskCompletionSource.Task;

    public void Complete(TResult result)
    {
        this.taskCompletionSource.TrySetResult(new NavigationResult<TResult>.Completed(result));
    }

    public override void Cancel()
    {
        this.taskCompletionSource.TrySetResult(new NavigationResult<TResult>.Cancelled());
    }
}
