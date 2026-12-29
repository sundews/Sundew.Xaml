// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ReferencedRoutes.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;

/// <summary>
/// Finds what the generator made in referenced assemblies.
/// </summary>
internal static class ReferencedRoutes
{
    /// <summary>
    /// Finds the registrations, in the order of the references.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The class that registers the routes, and the view models that have no view yet, per assembly.</returns>
    public static IEnumerable<(INamedTypeSymbol Registration, IReadOnlyList<INamedTypeSymbol> WithoutView)> Find(Compilation compilation, CancellationToken cancellationToken)
    {
        if (compilation.GetTypeByMetadataName(NavigationSymbols.GeneratedRoutesAttribute) is not { } attributeType)
        {
            yield break;
        }

        var navigationName = attributeType.ContainingAssembly.Name;
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Reading the attributes of every assembly on each key press would be slow.
            if (!assembly.Modules.Any(module => module.ReferencedAssemblies.Any(x => x.Name == navigationName)))
            {
                continue;
            }

            if (NavigationSymbols.FindAttribute(assembly, attributeType) is { ConstructorArguments: [{ Value: INamedTypeSymbol registration }, { Kind: TypedConstantKind.Array } withoutView] })
            {
                yield return (registration, withoutView.Values.Select(x => x.Value).OfType<INamedTypeSymbol>().Where(x => compilation.IsSymbolAccessibleWithin(x, compilation.Assembly)).ToList());
            }
        }
    }
}
