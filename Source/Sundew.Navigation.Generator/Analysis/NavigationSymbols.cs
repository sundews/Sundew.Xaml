// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationSymbols.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Analysis;

using System.Linq;
using Microsoft.CodeAnalysis;

/// <summary>
/// The types of Sundew.Navigation and Sundew.Base.Identification that declarations are compared with.
/// </summary>
internal sealed class NavigationSymbols
{
    /// <summary>The metadata name of the attribute for persisted members.</summary>
    public const string PersistAttribute = "Sundew.Navigation.PersistAttribute";

    /// <summary>The metadata name of the attribute for route parameters.</summary>
    public const string RouteParametersAttribute = "Sundew.Navigation.RouteParametersAttribute";

    /// <summary>The metadata name of the attribute for routes.</summary>
    public const string RouteAttribute = "Sundew.Navigation.RouteAttribute";

    /// <summary>The metadata name of the attribute that turns on views by name.</summary>
    public const string ViewsByConventionAttribute = "Sundew.Navigation.ViewsByConventionAttribute";

    /// <summary>The metadata name of the attribute that generated code marks an assembly with.</summary>
    public const string GeneratedRoutesAttribute = "Sundew.Navigation.GeneratedRoutesAttribute";

    private NavigationSymbols(Compilation compilation, INamedTypeSymbol persist)
    {
        this.Compilation = compilation;
        this.Persist = persist;
        this.RouteParameters = compilation.GetTypeByMetadataName(RouteParametersAttribute);
        this.Route = compilation.GetTypeByMetadataName(RouteAttribute);
        this.ViewsByConvention = compilation.GetTypeByMetadataName(ViewsByConventionAttribute);
        this.StateContributor = compilation.GetTypeByMetadataName("Sundew.Navigation.IStateContributor");
        this.Routable = compilation.GetTypeByMetadataName("Sundew.Navigation.IRoutable");
        this.RoutableWithParameters = compilation.GetTypeByMetadataName("Sundew.Navigation.IRoutable`1");
        this.ResultReceiver = compilation.GetTypeByMetadataName("Sundew.Navigation.IResultReceiver`1");
        this.NavigationScope = compilation.GetTypeByMetadataName("Sundew.Navigation.INavigationScope");
        this.Navigator = compilation.GetTypeByMetadataName("Sundew.Navigation.INavigator");
        this.ServiceProvider = compilation.GetTypeByMetadataName("System.IServiceProvider");
        this.ValueIdentifiable = compilation.GetTypeByMetadataName("Sundew.Base.Identification.IValueIdentifiable`1");
        this.Component = compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Components.IComponent");
        this.ComponentParameter = compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Components.ParameterAttribute");
        this.Parsable = compilation.GetTypeByMetadataName("System.IParsable`1");
    }

    /// <summary>Gets the compilation.</summary>
    public Compilation Compilation { get; }

    /// <summary>Gets the PersistAttribute.</summary>
    public INamedTypeSymbol Persist { get; }

    /// <summary>Gets the RouteParametersAttribute.</summary>
    public INamedTypeSymbol? RouteParameters { get; }

    /// <summary>Gets the RouteAttribute.</summary>
    public INamedTypeSymbol? Route { get; }

    /// <summary>Gets the ViewsByConventionAttribute.</summary>
    public INamedTypeSymbol? ViewsByConvention { get; }

    /// <summary>Gets IStateContributor.</summary>
    public INamedTypeSymbol? StateContributor { get; }

    /// <summary>Gets IRoutable.</summary>
    public INamedTypeSymbol? Routable { get; }

    /// <summary>Gets IRoutable{TParameters}.</summary>
    public INamedTypeSymbol? RoutableWithParameters { get; }

    /// <summary>Gets IResultReceiver{TResult}.</summary>
    public INamedTypeSymbol? ResultReceiver { get; }

    /// <summary>Gets INavigationScope.</summary>
    public INamedTypeSymbol? NavigationScope { get; }

    /// <summary>Gets INavigator.</summary>
    public INamedTypeSymbol? Navigator { get; }

    /// <summary>Gets IServiceProvider.</summary>
    public INamedTypeSymbol? ServiceProvider { get; }

    /// <summary>Gets IComponent, which every Blazor component implements.</summary>
    public INamedTypeSymbol? Component { get; }

    /// <summary>Gets the ParameterAttribute of Blazor.</summary>
    public INamedTypeSymbol? ComponentParameter { get; }

    private INamedTypeSymbol? ValueIdentifiable { get; }

    private INamedTypeSymbol? Parsable { get; }

    /// <summary>
    /// Looks up the types.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>The types, or <c>null</c> if the compilation does not reference Sundew.Navigation.</returns>
    public static NavigationSymbols? Create(Compilation compilation)
    {
        return compilation.GetTypeByMetadataName(PersistAttribute) is { } persist ? new NavigationSymbols(compilation, persist) : null;
    }

    /// <summary>
    /// Finds an attribute.
    /// </summary>
    /// <param name="symbol">The symbol that may have it.</param>
    /// <param name="attributeType">The type of the attribute.</param>
    /// <returns>The attribute, or <c>null</c>.</returns>
    public static AttributeData? FindAttribute(ISymbol symbol, INamedTypeSymbol? attributeType)
    {
        return attributeType == null ? null : symbol.GetAttributes().FirstOrDefault(x => AreEqual(x.AttributeClass, attributeType));
    }

    /// <summary>
    /// Compares two types without their nullability.
    /// </summary>
    /// <param name="left">The one type.</param>
    /// <param name="right">The other type.</param>
    /// <returns><c>true</c>, if they are the same type.</returns>
    public static bool AreEqual(ISymbol? left, ISymbol? right)
    {
        return left != null && SymbolEqualityComparer.Default.Equals(left, right);
    }

    /// <summary>
    /// Determines whether a type has persisted state: by hand, or because this generator gives it some.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><c>true</c>, if it has.</returns>
    public bool IsStateContributor(ITypeSymbol type)
    {
        if (AreEqual(type, this.StateContributor) || type.AllInterfaces.Any(x => AreEqual(x, this.StateContributor)))
        {
            return true;
        }

        for (var current = type as INamedTypeSymbol; current is { TypeKind: TypeKind.Class }; current = current.BaseType)
        {
            if (StateReader.HasPersistedMembers(current, this))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Determines whether a type can be written and read as a whole: by hand, or because this generator makes it so.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><c>true</c>, if it can.</returns>
    public bool IsValueIdentifiable(ITypeSymbol type)
    {
        return FindAttribute(type, this.RouteParameters) != null || this.ImplementsValueIdentifiable(type);
    }

    /// <summary>
    /// Determines whether a type declares that it can be written and read as a whole.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><c>true</c>, if it does.</returns>
    public bool ImplementsValueIdentifiable(ITypeSymbol type)
    {
        return ImplementsForItself(type, this.ValueIdentifiable);
    }

    /// <summary>
    /// Determines whether a type parses its own text.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><c>true</c>, if it does.</returns>
    public bool IsParsable(ITypeSymbol type)
    {
        return ImplementsForItself(type, this.Parsable);
    }

    /// <summary>
    /// Determines whether generated code in this assembly can name a symbol.
    /// </summary>
    /// <param name="symbol">The symbol.</param>
    /// <returns><c>true</c>, if it can.</returns>
    public bool IsAccessible(ISymbol symbol)
    {
        return this.Compilation.IsSymbolAccessibleWithin(symbol, this.Compilation.Assembly);
    }

    private static bool ImplementsForItself(ITypeSymbol type, INamedTypeSymbol? interfaceType)
    {
        return type.AllInterfaces.Any(x => AreEqual(x.OriginalDefinition, interfaceType) && AreEqual(x.TypeArguments[0], type));
    }
}
