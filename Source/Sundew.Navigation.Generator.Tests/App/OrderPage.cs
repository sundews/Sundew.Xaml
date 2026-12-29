// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OrderPage.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

public sealed class OrderPage(IOrderService orders)
{
    public IOrderService Orders { get; } = orders;
}
