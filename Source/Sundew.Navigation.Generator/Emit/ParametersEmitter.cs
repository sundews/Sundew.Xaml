// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ParametersEmitter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Emit;

using System.Linq;
using Sundew.Navigation.Generator.Analysis;
using Sundew.Navigation.Generator.Model;

/// <summary>
/// Implements IValueIdentifiable{TValue} for a type with the RouteParametersAttribute.
/// The members are explicit, so they do not get in the way of a parameter named Id.
/// </summary>
internal static class ParametersEmitter
{
    private const string Identification = "global::Sundew.Base.Identification";

    /// <summary>
    /// Writes the file.
    /// </summary>
    /// <param name="model">The type.</param>
    /// <returns>The code.</returns>
    public static string Emit(ParametersModel model)
    {
        var writer = new CodeWriter();
        var type = model.Type.FullName;
        writer.OpenType(model.Type, $"{Identification}.IValueIdentifiable<{type}>");
        writer.Line("/// <inheritdoc/>");
        writer.Line(GeneratedCode.Attribute);
        writer.Line($"{Identification}.ValueId {Identification}.IIdentifiable<{Identification}.ValueId>.Id => (({Identification}.IValueIdentifiable)this).GetId(default);");
        writer.Line();
        writer.Line("/// <inheritdoc/>");
        writer.Line(GeneratedCode.Attribute);
        writer.Line($"static {type} {Identification}.IValueIdentifiable<{type}>.From({type} value, {Identification}.ValueId valueId, global::System.IFormatProvider? formatProvider)");
        writer.Open();
        var arguments = model.Members.Where(x => x.ParameterName != null).Select(x => $"{Names.Identifier(x.ParameterName!)}: {Read(x)}").ToList();
        var initializers = model.Members.Where(x => x.ParameterName == null).Select(x => $"{Names.Identifier(x.Name)} = {Read(x)}").ToList();
        writer.Line($"return new {type}(");
        writer.Indent(1);
        for (var i = 0; i < arguments.Count; i++)
        {
            writer.Line(arguments[i] + (i < arguments.Count - 1 ? "," : string.Empty));
        }

        writer.Indent(-1);
        writer.Line(initializers.Count == 0 ? ");" : ")");
        if (initializers.Count > 0)
        {
            writer.Open();
            foreach (var initializer in initializers)
            {
                writer.Line(initializer + ",");
            }

            writer.Close();
            writer.Line(";");
        }

        writer.Close();
        writer.Line();
        writer.Line("/// <inheritdoc/>");
        writer.Line(GeneratedCode.Attribute);
        writer.Line($"{Identification}.ValueId {Identification}.IValueIdentifiable.GetId({Identification}.ValueIdOptions options)");
        writer.Open();
        writer.Line($"var builder = new {Identification}.ValueIdBuilder(typeof({type}), options);");
        foreach (var member in model.Members)
        {
            writer.Line($"{ValueEmitter.Add("builder", "this", member)};");
        }

        writer.Line("return builder.Build();");
        writer.Close();
        writer.CloseType(model.Type);
        return writer.ToString();
    }

    private static string Read(MemberModel member)
    {
        return ValueEmitter.Read("valueId", $"value.{Names.Identifier(member.Name)}", member);
    }
}
