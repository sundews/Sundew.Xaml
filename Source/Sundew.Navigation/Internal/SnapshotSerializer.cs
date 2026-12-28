// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SnapshotSerializer.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System;
using System.Text.Encodings.Web;
using System.Text.Json;

/// <summary>
/// Writes a session as JSON in which each entry stays readable text.
/// </summary>
internal static class SnapshotSerializer
{
    public const int Version = 1;

    // The text goes to a store and never into HTML, so & and < do not need escaping.
    private static readonly SnapshotContext Context = new(new JsonSerializerOptions(SnapshotContext.Default.Options) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    public static string Serialize(SessionSnapshot snapshot)
    {
        return JsonSerializer.Serialize(snapshot, Context.SessionSnapshot);
    }

    public static SessionSnapshot Deserialize(string session)
    {
        var snapshot = JsonSerializer.Deserialize(session, Context.SessionSnapshot);
        return snapshot switch
        {
            null or { Navigator: null } or { Navigator.Entries: null } => throw new FormatException("The saved session has no history."),
            { Version: not Version } => throw new NotSupportedException($"The saved session has the version {snapshot.Version}, but only {Version} can be read."),
            _ => snapshot,
        };
    }
}
