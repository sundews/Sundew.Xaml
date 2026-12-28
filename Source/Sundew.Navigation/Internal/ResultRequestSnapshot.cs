// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ResultRequestSnapshot.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Internal;

using System.Globalization;
using Sundew.Base.Identification;

internal sealed record ResultRequestSnapshot(uint EntryKey, string Id)
{
    public static ResultRequestSnapshot From(ResultRequest request)
    {
        return new ResultRequestSnapshot(request.EntryKey.Number, request.Id.ToString());
    }

    public ResultRequest ToRequest()
    {
        return new ResultRequest(new InstanceId(this.EntryKey), Sundew.Base.Identification.Id.Parse(this.Id, CultureInfo.InvariantCulture));
    }
}
