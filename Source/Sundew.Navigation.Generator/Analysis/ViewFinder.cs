// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ViewFinder.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Sundew.Navigation.Generator.Model;

/// <summary>
/// Finds views by the names of their view models, in an assembly that asks for it.
/// </summary>
internal static class ViewFinder
{
    private const string ViewModelSuffix = "ViewModel";
    private const string ViewSuffix = "View";

    /// <summary>
    /// Determines whether the assembly has the ViewsByConventionAttribute.
    /// </summary>
    /// <param name="symbols">The known types.</param>
    /// <returns><c>true</c>, if it has.</returns>
    public static bool IsEnabled(NavigationSymbols symbols)
    {
        return NavigationSymbols.FindAttribute(symbols.Compilation.Assembly, symbols.ViewsByConvention) != null;
    }

    /// <summary>
    /// Finds the views of view models that have none.
    /// </summary>
    /// <param name="viewModels">The full names and the names of the view models.</param>
    /// <param name="symbols">The known types.</param>
    /// <param name="report">Called for what is wrong.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The views.</returns>
    public static IEnumerable<ViewRegistration> Find(IEnumerable<(string FullName, string Name, Location? Location)> viewModels, NavigationSymbols symbols, Action<Diagnostic>? report, CancellationToken cancellationToken)
    {
        foreach (var (fullName, name, location) in viewModels)
        {
            var viewName = (name.EndsWith(ViewModelSuffix, StringComparison.Ordinal) ? name.Substring(0, name.Length - ViewModelSuffix.Length) : name) + ViewSuffix;
            var views = symbols.Compilation.GetSymbolsWithName(viewName, SymbolFilter.Type, cancellationToken)
                .OfType<INamedTypeSymbol>()
                .Where(x => x is { TypeKind: TypeKind.Class, IsAbstract: false, IsStatic: false, IsGenericType: false } && symbols.IsAccessible(x))
                .ToList();
            if (views.Count != 1)
            {
                report?.Invoke(Diagnostic.Create(Diagnostics.NoViewByConvention, location, views.Count == 0 ? "There is no view" : $"There are {views.Count} views", name, viewName));
                continue;
            }

            if (RouteReader.ReadView(fullName, views[0], symbols, views[0].Locations.FirstOrDefault(), report) is { } view)
            {
                yield return view;
            }
        }
    }
}
