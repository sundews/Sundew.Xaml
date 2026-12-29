// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OrdersViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

[Route("orders")]
public sealed partial class OrdersViewModel : IRoutable
{
    [Persist]
    public string Filter { get; set; } = string.Empty;
}
