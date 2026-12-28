// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FailingViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Tests.App;

using System;

public sealed class FailingViewModel : IRoutable
{
    public FailingViewModel()
    {
        throw new NotSupportedException("This view model cannot be created.");
    }
}
