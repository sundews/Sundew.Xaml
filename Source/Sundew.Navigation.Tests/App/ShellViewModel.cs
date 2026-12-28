// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ShellViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests.App;

using System;

public sealed class ShellViewModel : PageViewModel, IRoutable
{
    public ShellViewModel(INavigationScope scope)
        : base(scope)
    {
        this.Tabs = scope.CreateNavigator("tabs");
        WhenCreated?.Invoke(this);
    }

    [field: ThreadStatic]
    public static Action<ShellViewModel>? WhenCreated { get; set; }

    public INavigator Tabs { get; }
}
