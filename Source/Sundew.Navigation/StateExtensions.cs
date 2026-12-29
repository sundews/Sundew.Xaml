// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StateExtensions.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Sundew.Base.Identification;

/// <summary>
/// Extends the state builder and the state with nested state contributors.
/// </summary>
public static class StateExtensions
{
    /// <summary>
    /// Adds the state of a nested contributor as a named branch.
    /// </summary>
    /// <param name="state">The state of the parent.</param>
    /// <param name="contributor">The nested contributor, <c>null</c> adds nothing.</param>
    /// <param name="name">The name of the branch, filled in by the compiler.</param>
    /// <returns>The builder.</returns>
    public static ValueIdBuilder AddState(this ValueIdBuilder state, IStateContributor? contributor, [CallerArgumentExpression(nameof(contributor))] string? name = null)
    {
        if (contributor == null)
        {
            return state;
        }

        var contributorState = new ValueIdBuilder(contributor.GetType(), state.Options);
        contributor.CaptureState(contributorState);
        return state.Add(contributorState.Build(), name);
    }

    /// <summary>
    /// Restores a nested contributor from its branch. Does nothing if there is no such branch.
    /// </summary>
    /// <param name="state">The state of the parent.</param>
    /// <param name="contributor">The nested contributor.</param>
    /// <param name="formatProvider">The format provider.</param>
    /// <param name="name">The name of the branch, filled in by the compiler.</param>
    public static void RestoreChild(this ValueId state, IStateContributor? contributor, IFormatProvider formatProvider, [CallerArgumentExpression(nameof(contributor))] string? name = null)
    {
        if (contributor != null && name != null && state.TryGetValueId(name, out var contributorState) && contributorState.Value is ComplexValue)
        {
            contributor.RestoreState(contributorState, formatProvider);
        }
    }

    /// <summary>
    /// Determines whether a value was written as <c>null</c>, which reading it with <see cref="ValueId.GetScalar{TValue}"/> does not tell from one that is missing.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <param name="name">The name of the value.</param>
    /// <returns><c>true</c>, if the value is there and is <c>null</c>.</returns>
    public static bool IsNull(this ValueId state, string name)
    {
        return state.TryGetValueId(name, out var value) && IsNull(value);
    }

    /// <summary>
    /// Gets an enum, which <see cref="ValueId.GetScalar{TValue}"/> cannot read.
    /// </summary>
    /// <typeparam name="TEnum">The type of the enum.</typeparam>
    /// <param name="state">The state.</param>
    /// <param name="defaultValue">The value to use if there is none in the state.</param>
    /// <param name="name">The name of the value, filled in by the compiler.</param>
    /// <returns>The value.</returns>
    public static TEnum GetEnum<TEnum>(this ValueId state, TEnum defaultValue, [CallerArgumentExpression(nameof(defaultValue))] string? name = null)
        where TEnum : struct, Enum
    {
        return name != null && state.TryGetValueId(name, out var value) && !IsNull(value) ? ParseEnum<TEnum>(value) : defaultValue;
    }

    /// <summary>
    /// Gets a list of enums, which <see cref="ValueId.GetScalars{TValue}"/> cannot read.
    /// </summary>
    /// <typeparam name="TEnum">The type of the enum.</typeparam>
    /// <param name="state">The state.</param>
    /// <param name="defaultValue">The value to use if there is no list in the state.</param>
    /// <param name="name">The name of the value, filled in by the compiler.</param>
    /// <returns>The values.</returns>
    public static IReadOnlyList<TEnum> GetEnums<TEnum>(this ValueId state, IReadOnlyList<TEnum> defaultValue, [CallerArgumentExpression(nameof(defaultValue))] string? name = null)
        where TEnum : struct, Enum
    {
        return name != null && state.TryGetValueId(name, out var value) && value.Value is ArrayValue array ? array.Items.Select(ParseEnum<TEnum>).ToArray() : defaultValue;
    }

    private static bool IsNull(ValueId value)
    {
        return value.Value is LiteralValue { Value: LiteralValue.Null };
    }

    private static TEnum ParseEnum<TEnum>(ValueId value)
        where TEnum : struct, Enum
    {
        var text = value.Value is ScalarValue scalarValue ? scalarValue.Value : value.ToString();
        return Enum.TryParse<TEnum>(text, out var result) ? result : throw new FormatException($"'{text}' is not a value of {typeof(TEnum)}.");
    }
}
