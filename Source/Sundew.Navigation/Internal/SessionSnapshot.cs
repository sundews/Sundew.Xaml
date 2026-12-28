// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SessionSnapshot.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

internal sealed record SessionSnapshot(int Version, uint LastKey, NavigatorSnapshot Navigator);
