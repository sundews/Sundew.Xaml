// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EntrySnapshot.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System.Collections.Generic;
using System.Globalization;
using Sundew.Base.Identification;

internal sealed record EntrySnapshot(
    uint Key,
    string Id,
    ResultRequestSnapshot? ResultRequest,
    IReadOnlyList<NavigatorSnapshot>? Navigators,
    IReadOnlyList<DialogSnapshot>? Dialogs)
{
    public Id ParseId()
    {
        return Sundew.Base.Identification.Id.Parse(this.Id, CultureInfo.InvariantCulture);
    }
}
