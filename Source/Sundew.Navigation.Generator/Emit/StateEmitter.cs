// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StateEmitter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Emit;

using Sundew.Navigation.Generator.Analysis;
using Sundew.Navigation.Generator.Model;

/// <summary>
/// Implements IStateContributor for a type with persisted members.
/// </summary>
internal static class StateEmitter
{
    /// <summary>
    /// Writes the file.
    /// </summary>
    /// <param name="model">The type.</param>
    /// <returns>The code.</returns>
    public static string Emit(StateModel model)
    {
        var writer = new CodeWriter();
        writer.OpenType(model.Type, "global::Sundew.Navigation.IStateContributor");
        writer.Line("/// <inheritdoc/>");
        writer.Line(GeneratedCode.Attribute);
        writer.Line($"public {model.Modifier}void CaptureState(global::Sundew.Base.Identification.ValueIdBuilder state)");
        writer.Open();
        if (model.CallsBase)
        {
            writer.Line("base.CaptureState(state);");
        }

        foreach (var member in model.Members)
        {
            writer.Line($"{ValueEmitter.Add("state", "this", member)};");
        }

        writer.Close();
        writer.Line();
        writer.Line("/// <inheritdoc/>");
        writer.Line(GeneratedCode.Attribute);
        writer.Line($"public {model.Modifier}void RestoreState(global::Sundew.Base.Identification.ValueId state, global::System.IFormatProvider formatProvider)");
        writer.Open();
        if (model.CallsBase)
        {
            writer.Line("base.RestoreState(state, formatProvider);");
        }

        foreach (var member in model.Members)
        {
            ValueEmitter.Restore(writer, "state", member);
        }

        writer.Close();
        writer.CloseType(model.Type);
        return writer.ToString();
    }
}
