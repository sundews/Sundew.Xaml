// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ValueEmitter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Emit;

using Sundew.Navigation.Generator.Analysis;
using Sundew.Navigation.Generator.Model;

/// <summary>
/// Writes the code that adds a member to a ValueIdBuilder and reads it from a ValueId.
/// </summary>
internal static class ValueEmitter
{
    private const string StateExtensions = "global::Sundew.Navigation.StateExtensions";
    private const string Collections = "global::System.Collections.Generic";

    /// <summary>
    /// Writes the expression that adds a member.
    /// </summary>
    /// <param name="builder">The expression for the builder.</param>
    /// <param name="owner">The expression for the owner of the member.</param>
    /// <param name="member">The member.</param>
    /// <returns>The expression.</returns>
    public static string Add(string builder, string owner, MemberModel member)
    {
        var current = $"{owner}.{Names.Identifier(member.Name)}";
        var name = Names.Literal(member.Name);
        if (member.Value.Kind == ValueKind.Contributor)
        {
            return $"{StateExtensions}.AddState({builder}, {current}, {name})";
        }

        return member.Value is { IsImmutableArray: true, Nullability: Nullability.None }
            ? $"{builder}.Add({current}.IsDefault ? [] : {current}, {name})"
            : $"{builder}.Add({current}, {name})";
    }

    /// <summary>
    /// Writes the expression that reads a member, or gives the current value if the text does not have the member.
    /// </summary>
    /// <param name="valueId">The expression for the ValueId.</param>
    /// <param name="current">The expression for the current value.</param>
    /// <param name="member">The member.</param>
    /// <returns>The expression.</returns>
    public static string Read(string valueId, string current, MemberModel member)
    {
        var value = member.Value;
        var name = Names.Literal(member.Name);
        if (value is { Nullability: Nullability.None, IsCollection: false })
        {
            // A reference can still be null when it is set later than the state is restored.
            return value.InitialValue == null
                ? ReadPresent(valueId, current, current, name, value)
                : $"{valueId}.TryGetValueId({name}, out _) && !{StateExtensions}.IsNull({valueId}, {name}) ? {ReadPresent(valueId, $"{current} ?? {value.InitialValue}", current, name, value)} : {current}";
        }

        var initialValue = value switch
        {
            { Kind: ValueKind.Value, Nullability: Nullability.Reference } => $"{current} ?? {value.InitialValue}",
            { Kind: ValueKind.Value } => value.InitialValue!,
            _ => $"default({value.Type})",
        };
        var present = ReadPresent(valueId, initialValue, current, name, value);
        var nullable = value.Nullability switch
        {
            Nullability.Struct when !value.IsCollection => $"{StateExtensions}.IsNull({valueId}, {name}) ? ({value.Type}?)null : {present}",
            Nullability.None => present,
            _ => $"{StateExtensions}.IsNull({valueId}, {name}) ? null : {present}",
        };
        return $"!{valueId}.TryGetValueId({name}, out _) ? {current} : {nullable}";
    }

    /// <summary>
    /// Writes the statements that restore a member of <c>this</c>.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="state">The expression for the state.</param>
    /// <param name="member">The member.</param>
    public static void Restore(CodeWriter writer, string state, MemberModel member)
    {
        var current = $"this.{Names.Identifier(member.Name)}";
        var name = Names.Literal(member.Name);
        var value = member.Value;
        if (value.Kind == ValueKind.Contributor)
        {
            writer.Line($"{StateExtensions}.RestoreChild({state}, {current}, formatProvider, {name});");
            return;
        }

        if (!value.IsCollection || (member.CanSet && value.CanAssign))
        {
            writer.Line($"{current} = {Read(state, current, member)};");
            return;
        }

        // The collection stays the same one, because others may hold on to it.
        var collectionType = value.IsDictionary ? $"{Collections}.ICollection<{Collections}.KeyValuePair<{value.KeyType}, {value.Type}>>" : $"{Collections}.ICollection<{value.Type}>";
        writer.Line($"if ({state}.TryGetValueId({name}, out _) && {current} is {collectionType} current{Names.Sanitize(member.Name)})");
        writer.Open();
        writer.Line($"current{Names.Sanitize(member.Name)}.Clear();");
        writer.Line($"foreach (var item in {ReadItems(state, name, value)})");
        writer.Open();
        writer.Line($"current{Names.Sanitize(member.Name)}.Add(item);");
        writer.Close();
        writer.Close();
    }

    private static string ReadPresent(string valueId, string initialValue, string current, string name, ValueModel value)
    {
        return value.Kind switch
        {
            ValueKind.Scalar => $"{valueId}.GetScalar<{value.Type}>({initialValue}, formatProvider, {name})",
            ValueKind.Enum => $"{StateExtensions}.GetEnum<{value.Type}>({valueId}, {initialValue}, {name})",
            ValueKind.Value => $"{valueId}.GetValue<{value.Type}>({initialValue}, formatProvider, {name})",
            _ when !value.IsDictionary => $"[.. {ReadItems(valueId, name, value)}]",
            _ when value.DictionaryTarget == DictionaryTarget.ReadOnly => ReadItems(valueId, name, value),
            _ => $"new {Collections}.Dictionary<{value.KeyType}, {value.Type}>({ReadItems(valueId, name, value)}{(value.DictionaryTarget == DictionaryTarget.WithComparer ? $", {current}?.Comparer" : string.Empty)})",
        };
    }

    private static string ReadItems(string valueId, string name, ValueModel value)
    {
        return value.Kind switch
        {
            ValueKind.Scalars => $"{valueId}.GetScalars<{value.Type}>([], formatProvider, {name})",
            ValueKind.Enums => $"{StateExtensions}.GetEnums<{value.Type}>({valueId}, [], {name})",
            ValueKind.Values => $"{valueId}.GetValues<{value.Type}>([], {value.InitialValue}, formatProvider, {name})",
            ValueKind.ScalarDictionary => $"{valueId}.GetScalarDictionary<{value.KeyType}, {value.Type}>(new {Collections}.Dictionary<{value.KeyType}, {value.Type}>(), formatProvider, {name})",
            _ => $"{valueId}.GetValueDictionary<{value.KeyType}, {value.Type}>(new {Collections}.Dictionary<{value.KeyType}, {value.Type}>(), {value.InitialValue}, formatProvider, {name})",
        };
    }
}
