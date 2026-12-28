// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CallbackErrors.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;

/// <summary>
/// Collects what the app throws in callbacks, so a navigation is always carried out to its end before the caller hears about it.
/// </summary>
internal sealed class CallbackErrors
{
    private readonly List<Exception> exceptions = new();

    public Exception? First => this.exceptions.Count > 0 ? this.exceptions[0] : null;

    public void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            this.exceptions.Add(exception);
        }
    }

    public async ValueTask RunAsync(Func<ValueTask> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            this.exceptions.Add(exception);
        }
    }

    public void Throw()
    {
        switch (this.exceptions.Count)
        {
            case 0:
                return;
            case 1:
                ExceptionDispatchInfo.Throw(this.exceptions[0]);
                return;
            default:
                throw new AggregateException(this.exceptions);
        }
    }
}
