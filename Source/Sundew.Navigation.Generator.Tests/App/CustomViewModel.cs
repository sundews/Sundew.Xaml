// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CustomViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests.App;

[Route("custom", CustomFactory = true)]
public sealed class CustomViewModel(string title) : IRoutable
{
    public string Title { get; } = title;
}
