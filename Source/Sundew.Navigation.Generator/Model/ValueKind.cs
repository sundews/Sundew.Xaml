// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValueKind.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Model;

/// <summary>
/// How a value is written to and read from a ValueId.
/// </summary>
internal enum ValueKind
{
    /// <summary>A type that parses its own text.</summary>
    Scalar,

    /// <summary>An enum, written by name.</summary>
    Enum,

    /// <summary>A type that implements IValueIdentifiable.</summary>
    Value,

    /// <summary>A nested IStateContributor.</summary>
    Contributor,

    /// <summary>A list of scalars.</summary>
    Scalars,

    /// <summary>A list of enums.</summary>
    Enums,

    /// <summary>A list of values.</summary>
    Values,

    /// <summary>A dictionary of scalars.</summary>
    ScalarDictionary,

    /// <summary>A dictionary with scalar keys and values that implement IValueIdentifiable.</summary>
    ValueDictionary,
}
