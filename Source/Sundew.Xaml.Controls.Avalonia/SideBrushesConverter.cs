// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SideBrushesConverter.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Controls;

using System;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using global::Avalonia.Media;

/// <summary>
/// Converts to and from <see cref="SideBrushes"/>.
/// </summary>
public class SideBrushesConverter : TypeConverter
{
    /// <summary>
    /// Determines whether this instance can convert from the specified type descriptor context and source type.
    /// </summary>
    /// <param name="context">The type descriptor context.</param>
    /// <param name="sourceType">The source type.</param>
    /// <returns><c>true</c>, if the source type can be converted, otherwise <c>false</c>.</returns>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
    {
        return Type.GetTypeCode(sourceType) == TypeCode.String;
    }

    /// <summary>
    /// Determines whether this converter can convert an object to the specified destination type, using the provided context.
    /// </summary>
    /// <param name="context">The type descriptor context.</param>
    /// <param name="destinationType">The destination type.</param>
    /// <returns><c>true</c>, if the destination type is string; otherwise, <c>false</c>.</returns>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
    {
        return destinationType == typeof(string);
    }

    /// <summary>
    /// Converts the given object to the type of this converter, using the specified context and culture information.
    /// </summary>
    /// <param name="context">The type descriptor context.</param>
    /// <param name="culture">The culture info.</param>
    /// <param name="value">The value.</param>
    /// <returns>The converted value.</returns>
    /// <exception cref="FormatException">Thrown if the source cannot be converted.</exception>
    public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object? value)
    {
        if (value is not string text)
        {
            throw this.GetConvertFromException(value);
        }

        return FromString(text, culture);
    }

    /// <summary>
    /// Converts a SideBrushes object to the specified destination type, using the provided context and culture information.
    /// </summary>
    /// <param name="context">The type descriptor context.</param>
    /// <param name="culture">The culture info.</param>
    /// <param name="value">The value.</param>
    /// <param name="destinationType">The destination type.</param>
    /// <returns>The converted value.</returns>
    /// <exception cref="ArgumentException">Thrown if value is not a SideBrushes instance, or if the conversion to the specified destinationType is not supported.</exception>
    public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        if (value is not SideBrushes sideBrushes)
        {
            throw new ArgumentException("Value must be SideBrushes", nameof(value));
        }

        if (destinationType != typeof(string))
        {
            throw new ArgumentException("Could not convert type", nameof(value));
        }

        var listSeparator = GetListSeparator(culture);
        var stringBuilder = new StringBuilder(128);
        stringBuilder.Append(sideBrushes.Left);
        stringBuilder.Append(listSeparator);
        stringBuilder.Append(sideBrushes.Top);
        stringBuilder.Append(listSeparator);
        stringBuilder.Append(sideBrushes.Right);
        stringBuilder.Append(listSeparator);
        stringBuilder.Append(sideBrushes.Bottom);
        return stringBuilder.ToString();
    }

    internal static SideBrushes FromString(string text, CultureInfo? cultureInfo)
    {
        var listSeparator = GetListSeparator(cultureInfo);
        var values = text.Split(listSeparator);
        switch (values.Length)
        {
            case 1:
                return new SideBrushes(ParseBrush(values[0]));
            case 2:
                return new SideBrushes(ParseBrush(values[0]), ParseBrush(values[1]));
            case 4:
                return new SideBrushes(
                    ParseBrush(values[0]),
                    ParseBrush(values[1]),
                    ParseBrush(values[2]),
                    ParseBrush(values[3]));
        }

        throw new FormatException("Invalid SideBrushes");
    }

    private static IBrush ParseBrush(string text)
    {
        return Brush.Parse(text.Trim());
    }

    private static char GetListSeparator(CultureInfo? cultureInfo)
    {
        if (cultureInfo == null)
        {
            return ',';
        }

        return cultureInfo.NumberFormat.NumberDecimalSeparator == "," ? '.' : ',';
    }
}
