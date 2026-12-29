// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConfirmParameters.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Xaml.Avalonia.Development.Tester.Navigation;

using Sundew.Navigation;

[RouteParameters]
public sealed partial record ConfirmParameters(string Question);
