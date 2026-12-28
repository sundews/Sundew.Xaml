// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RestoreResult.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation;

using System;
using Sundew.DiscriminatedUnions;

/// <summary>
/// The outcome of restoring a session.
/// </summary>
[DiscriminatedUnion]
public abstract partial record RestoreResult
{
    /// <summary>
    /// The saved session was restored.
    /// </summary>
    /// <param name="Entry">The entry that is shown.</param>
    public sealed partial record Restored(NavigationEntry Entry) : RestoreResult;

    /// <summary>
    /// There was no saved session, so the start page was navigated to. Also if something else was navigated to while the session was loaded, which is kept then.
    /// </summary>
    /// <param name="Result">The outcome of that navigation.</param>
    public sealed partial record Started(NavigationResult Result) : RestoreResult;

    /// <summary>
    /// The saved session could not be restored, so the start page was navigated to instead.
    /// </summary>
    /// <param name="Result">The outcome of navigating to the start page.</param>
    /// <param name="Error">Why the session could not be restored.</param>
    public sealed partial record Recovered(NavigationResult Result, Exception Error) : RestoreResult;
}
