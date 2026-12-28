// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PageState.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System.Collections.Generic;
using Sundew.Base.Identification;

internal sealed record PageState(Arguments? Fragment, IReadOnlyList<NavigatorSnapshot> Navigators, IReadOnlyList<DialogSnapshot> Dialogs);
