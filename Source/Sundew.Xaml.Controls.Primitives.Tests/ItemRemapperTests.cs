// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ItemRemapperTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls.Primitives.Tests;

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using AwesomeAssertions;
using TUnit.Core;

public class ItemRemapperTests
{
    public static IEnumerable<Func<(NotifyCollectionChangedEventArgs Change, int OldCount, int NewCount, int[] Expected)>> Changes()
    {
        yield return () => (new(NotifyCollectionChangedAction.Add, new object[] { "x", "y" }, 1), 3, 5, [0, 3, 4]);
        yield return () => (new(NotifyCollectionChangedAction.Remove, new object[] { "b" }, 1), 3, 2, [0, -1, 1]);
        yield return () => (new(NotifyCollectionChangedAction.Replace, (object)"x", (object)"b", 1), 3, 3, [0, -1, 2]);

        // (item, new index, old index): b moves from 1 to 3, giving a c d b e.
        yield return () => (new(NotifyCollectionChangedAction.Move, (object)"b", 3, 1), 5, 5, [0, 3, 1, 2, 4]);

        // d moves from 3 to 0, giving d a b c e.
        yield return () => (new(NotifyCollectionChangedAction.Move, (object)"d", 0, 3), 5, 5, [1, 2, 3, 0, 4]);
    }

    [Test]
    [Arguments("abc", "xabc", new[] { 1, 2, 3 })]
    [Arguments("abc", "ac", new[] { 0, -1, 1 })]
    [Arguments("abc", "cab", new[] { 1, 2, 0 })]
    [Arguments("aab", "baa", new[] { 1, 2, 0 })]
    [Arguments("abc", "xyz", new[] { -1, -1, -1 })]
    public void Map_When_TheItemsChange_Then_ResultShouldBeEachOldItemsNewIndex(string before, string after, int[] expected)
    {
        Map(before, after).Should().Equal(expected);
    }

    [Test]
    [Arguments("abcd", "acd", 1, 1)] // Removed: the next page moves up into its place.
    [Arguments("abc", "ab", 2, 1)] // Removed last: the one before.
    [Arguments("abc", "axc", 1, 1)] // Replaced: the replacement.
    [Arguments("abc", "xyz", 2, 2)] // All new: the same number.
    [Arguments("abc", "x", 2, 0)]
    [Arguments("abc", "xabc", 0, 1)]
    public void Follow_When_APageMovedOrWentAway_Then_ResultShouldBeWhereItOrItsReplacementWent(string before, string after, int index, int expected)
    {
        ItemRemapper.Follow(Map(before, after), index, after.Length).Should().Be(expected);
    }

    [Test]
    [MethodDataSource(nameof(Changes))]
    public void FromChange_When_TheChangeReportsIndices_Then_ResultShouldBeTheMapFromThem(NotifyCollectionChangedEventArgs change, int oldCount, int newCount, int[] expected)
    {
        ItemRemapper.FromChange(change, oldCount, newCount).Should().Equal(expected);
    }

    [Test]
    public void FromChange_When_TheCollectionIsReset_Then_ResultShouldBeNull()
    {
        ItemRemapper.FromChange(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset), 3, 3).Should().BeNull();
    }

    private static int[] Map(string before, string after) =>
        ItemRemapper.Map([.. before.Select(c => (object?)c.ToString())], [.. after.Select(c => (object?)c.ToString())]);
}
