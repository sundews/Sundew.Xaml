// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InvalidParametersException.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System;
using Sundew.Base.Identification;

internal sealed class InvalidParametersException(Id id, Exception innerException)
    : FormatException($"The parameters of {id} cannot be read: {innerException.Message}", innerException);
