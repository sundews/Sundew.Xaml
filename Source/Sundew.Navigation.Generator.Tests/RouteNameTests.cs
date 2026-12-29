// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RouteNameTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests;

using System;
using System.Linq;
using AwesomeAssertions;
using Sundew.Navigation.Generator.Analysis;
using Sundew.Navigation.Generator.Tests.App;

public class RouteNameTests
{
    [Test]
    public void IsValid_When_ANameIsAccepted_Then_TheBuilderShouldAcceptItToo()
    {
        var names = Enumerable.Range(' ', '~' - ' ' + 1).Select(x => (char)x).Append('é')
            .SelectMany(x => new[] { $"a{x}b", $"{x}a", $"a{x}", $"a/{x}b", $"a/b{x}/c" })
            .Concat([string.Empty, "/", "a//b", "a/b/c/d", "1/2"])
            .ToList();

        var acceptedByOneOnly = names.Where(x => RouteName.IsValid(x) && !IsAccepted(x)).ToList();

        acceptedByOneOnly.Should().BeEmpty();
        names.Count(RouteName.IsValid).Should().BeGreaterThan(300);
    }

    private static bool IsAccepted(string name)
    {
        try
        {
            NavigationBuilder.Create(new Services()).AddRoute(name, (_, _) => new OrdersViewModel());
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
