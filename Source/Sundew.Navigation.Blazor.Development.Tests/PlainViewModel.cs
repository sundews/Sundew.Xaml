// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PlainViewModel.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Blazor.Development.Tests;

using System.ComponentModel;
using Sundew.Navigation;

/// <summary>
/// A page that is not in the generated routes and views.
/// </summary>
public sealed class PlainViewModel : IRoutable, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public string Text
    {
        get;
        set
        {
            field = value;
            this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.Text)));
        }
    } = "plain";

    public bool IsObserved => this.PropertyChanged != null;
}
