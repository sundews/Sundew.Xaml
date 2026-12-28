// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DialogPresenter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests.App;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public sealed class DialogPresenter : IDialogPresenter
{
    public List<NavigationDialog> Open { get; } = new();

    public int Closed { get; private set; }

    public Exception? ShowError { get; set; }

    public ValueTask ShowAsync(NavigationDialog dialog)
    {
        if (this.ShowError != null)
        {
            throw this.ShowError;
        }

        this.Open.Add(dialog);
        return ValueTask.CompletedTask;
    }

    public ValueTask CloseAsync(NavigationDialog dialog)
    {
        this.Closed++;
        this.Open.Remove(dialog);
        return ValueTask.CompletedTask;
    }
}
