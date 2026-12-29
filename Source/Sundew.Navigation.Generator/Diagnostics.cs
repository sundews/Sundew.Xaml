// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Diagnostics.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator;

using Microsoft.CodeAnalysis;

/// <summary>
/// The diagnostics of the analyzer. The generator leaves out what they are reported for.
/// </summary>
internal static class Diagnostics
{
    /// <summary>SNV0001: the type cannot get generated members.</summary>
    public static readonly DiagnosticDescriptor CannotExtendType = Error(
        "SNV0001",
        "Type cannot get generated members",
        "'{0}' cannot get generated members: {1}",
        "Persisted state and route parameters are implemented in another part of the type, so the type and the types that contain it have to be partial.");

    /// <summary>SNV0002: the type of a member cannot be written as text and read back.</summary>
    public static readonly DiagnosticDescriptor UnsupportedType = Error(
        "SNV0002",
        "Value cannot be written to the history",
        "'{0}' cannot be written to the history: {1}",
        "A value is kept as text. Supported are types that implement IParsable<T>, enums, types with [RouteParameters] or IValueIdentifiable<T>, lists and dictionaries of those, and in state also nested types with persisted state.");

    /// <summary>SNV0003: a persisted member cannot be read back into.</summary>
    public static readonly DiagnosticDescriptor CannotRestoreMember = Error(
        "SNV0003",
        "Persisted member cannot be restored",
        "'{0}' cannot be restored: {1}",
        "State is restored after the constructor has run, so a persisted member needs a setter, unless it is a collection that can be filled or has persisted state of its own.");

    /// <summary>SNV0004: the generated members clash with ones that are there already.</summary>
    public static readonly DiagnosticDescriptor ImplementedByHand = Error(
        "SNV0004",
        "Generated members clash with existing ones",
        "'{0}' cannot get generated members: {1}",
        "A type either has [Persist] members or implements IStateContributor by hand, and either has [RouteParameters] or implements IValueIdentifiable<T> by hand.");

    /// <summary>SNV0005: a constructor parameter of route parameters has no property to read its value from.</summary>
    public static readonly DiagnosticDescriptor NoPropertyForParameter = Error(
        "SNV0005",
        "Constructor parameter has no property",
        "'{0}' cannot be created from the history: {1}",
        "Route parameters are written from their properties and created with their constructor, so every constructor parameter needs a property with the same name and type.");

    /// <summary>SNV0006: a type with a route that cannot be navigated to.</summary>
    public static readonly DiagnosticDescriptor NotRoutable = Error(
        "SNV0006",
        "Type cannot have a route",
        "'{0}' cannot have a route: {1}",
        "A route belongs to a class that is not abstract or generic and that implements IRoutable or IRoutable<TParameters>.");

    /// <summary>SNV0007: a route name that cannot be part of a link.</summary>
    public static readonly DiagnosticDescriptor InvalidRouteName = Error(
        "SNV0007",
        "Route name is not valid",
        "'{0}' is not a valid name for a route: use letters, digits, '-', '_' and '.', with '/' between segments",
        "The name is part of links and saved sessions, where other characters have a meaning.");

    /// <summary>SNV0008: two routes with the same name.</summary>
    public static readonly DiagnosticDescriptor DuplicateRouteName = Error(
        "SNV0008",
        "Route name is used twice",
        "The route name '{0}' is also used by '{1}'",
        "A name leads to one view model.",
        WellKnownDiagnosticTags.CompilationEnd);

    /// <summary>SNV0009: the view model cannot be created by generated code.</summary>
    public static readonly DiagnosticDescriptor CannotCreateViewModel = Error(
        "SNV0009",
        "View model cannot be created",
        "'{0}' cannot be created: {1}; change the constructor, or set CustomFactory = true and pass a factory to NavigationBuilder.UseFactory",
        "A constructor parameter gets the parameters of the route, the INavigationScope, the INavigator or a service from the service provider.");

    /// <summary>SNV0010: the view model does not take the parameters of its route.</summary>
    public static readonly DiagnosticDescriptor ParametersNotUsed = new(
        "SNV0010",
        "Route parameters are not used",
        "The constructor of '{0}' does not take '{1}', so the view model does not get the parameters of its route",
        Category,
        DiagnosticSeverity.Warning,
        true);

    /// <summary>SNV0011: hand written parameters that generated code cannot create.</summary>
    public static readonly DiagnosticDescriptor NoInitialValue = Error(
        "SNV0011",
        "Value has no initial value",
        "'{0}' needs an initial value of '{1}': give the type [RouteParameters], a parameterless constructor or a static property named Default",
        "A value that is read back starts from an initial value, which supplies what the text leaves out.");

    /// <summary>SNV0012: the view cannot be created by generated code.</summary>
    public static readonly DiagnosticDescriptor CannotCreateView = Error(
        "SNV0012",
        "View cannot be created",
        "The view '{0}' cannot be created: {1}; change the constructor, or call NavigationBuilder.AddView instead",
        "A constructor parameter of a view gets a service from the service provider.");

    /// <summary>SNV0013: the naming convention does not lead to one view.</summary>
    public static readonly DiagnosticDescriptor NoViewByConvention = new(
        "SNV0013",
        "No view found by name",
        "{0} for '{1}'; name one '{2}', or set View on the route",
        Category,
        DiagnosticSeverity.Warning,
        true,
        "The assembly has [ViewsByConvention], which looks for one class named like the view model with View instead of ViewModel.",
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    /// <summary>SNV0014: a result that is lost when the app is closed while the other page is open.</summary>
    public static readonly DiagnosticDescriptor ResultNotReceived = new(
        "SNV0014",
        "Result is lost when the app is closed",
        "'{0}' does not implement 'IResultReceiver<{1}>', so the result is lost if the app is closed before it arrives",
        Category,
        DiagnosticSeverity.Info,
        true,
        "Awaiting a result ends with the app. After a restart the result is given to IResultReceiver<TResult>.OnResult instead.");

    /// <summary>SNV0015: [Persist] given to a property that another generator makes.</summary>
    public static readonly DiagnosticDescriptor AttributeNotSeen = Error(
        "SNV0015",
        "Persist is not seen here",
        "[{0}: Persist] is not seen by the generator: put [Persist] on a partial property, or on the field itself",
        "The attribute goes to a member that another generator or the compiler makes, and generators do not see what other generators make.");

    private const string Category = "Sundew.Navigation";

    private static DiagnosticDescriptor Error(string id, string title, string message, string description, params string[] tags)
    {
        return new DiagnosticDescriptor(id, title, message, Category, DiagnosticSeverity.Error, true, description, customTags: tags);
    }
}
