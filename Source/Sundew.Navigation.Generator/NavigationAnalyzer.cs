// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NavigationAnalyzer.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator;

using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Sundew.Navigation.Generator.Analysis;
using Sundew.Navigation.Generator.Model;

/// <summary>
/// Reports what <see cref="NavigationGenerator"/> cannot generate code for, and results that can get lost.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NavigationAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(
        Diagnostics.CannotExtendType,
        Diagnostics.UnsupportedType,
        Diagnostics.CannotRestoreMember,
        Diagnostics.ImplementedByHand,
        Diagnostics.NoPropertyForParameter,
        Diagnostics.NotRoutable,
        Diagnostics.InvalidRouteName,
        Diagnostics.DuplicateRouteName,
        Diagnostics.CannotCreateViewModel,
        Diagnostics.ParametersNotUsed,
        Diagnostics.NoInitialValue,
        Diagnostics.CannotCreateView,
        Diagnostics.NoViewByConvention,
        Diagnostics.ResultNotReceived,
        Diagnostics.AttributeNotSeen);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        if (NavigationSymbols.Create(context.Compilation) is not { } symbols)
        {
            return;
        }

        var routes = new ConcurrentBag<(RouteModel Route, Location? Location)>();
        context.RegisterSymbolAction(x => AnalyzeType(x, symbols, routes), SymbolKind.NamedType);
        context.RegisterOperationAction(x => AnalyzeInvocation(x, symbols), OperationKind.Invocation);
        context.RegisterSyntaxNodeAction(x => AnalyzeAttribute(x, symbols), SyntaxKind.Attribute);
        context.RegisterCompilationEndAction(x => AnalyzeRoutes(x, symbols, routes));
    }

    private static void AnalyzeType(SymbolAnalysisContext context, NavigationSymbols symbols, ConcurrentBag<(RouteModel Route, Location? Location)> routes)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        StateReader.Read(type, symbols, context.ReportDiagnostic);
        if (NavigationSymbols.FindAttribute(type, symbols.RouteParameters) != null)
        {
            ParametersReader.Read(type, symbols, context.ReportDiagnostic);
        }

        if (RouteReader.Read(type, symbols, context.ReportDiagnostic, context.CancellationToken) is { } route)
        {
            routes.Add((route, type.Locations.FirstOrDefault()));
        }
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context, NavigationSymbols symbols)
    {
        var method = ((IInvocationOperation)context.Operation).TargetMethod;
        if (method is not { Name: "NavigateForResultAsync" or "ShowDialogAsync", TypeArguments: { Length: 3 } typeArguments }
            || !NavigationSymbols.AreEqual(method.ContainingType, symbols.Navigator)
            || context.ContainingSymbol.ContainingType is not { } caller
            || !caller.AllInterfaces.Any(x => NavigationSymbols.AreEqual(x, symbols.Routable)))
        {
            return;
        }

        var result = typeArguments[2];
        if (!caller.AllInterfaces.Any(x => NavigationSymbols.AreEqual(x.OriginalDefinition, symbols.ResultReceiver) && NavigationSymbols.AreEqual(x.TypeArguments[0], result)))
        {
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.ResultNotReceived, context.Operation.Syntax.GetLocation(), caller.Name, result.Name));
        }
    }

    private static void AnalyzeAttribute(SyntaxNodeAnalysisContext context, NavigationSymbols symbols)
    {
        var attribute = (AttributeSyntax)context.Node;
        if (attribute.Parent is not AttributeListSyntax { Target.Identifier: var target, Parent: { } declaration })
        {
            return;
        }

        var isMadeByOthers = target.IsKind(SyntaxKind.PropertyKeyword) || (target.IsKind(SyntaxKind.FieldKeyword) && declaration is PropertyDeclarationSyntax);
        if (isMadeByOthers && NavigationSymbols.AreEqual(context.SemanticModel.GetTypeInfo(attribute, context.CancellationToken).Type, symbols.Persist))
        {
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.AttributeNotSeen, attribute.GetLocation(), target.Text));
        }
    }

    private static void AnalyzeRoutes(CompilationAnalysisContext context, NavigationSymbols symbols, ConcurrentBag<(RouteModel Route, Location? Location)> routes)
    {
        var sortedRoutes = routes.OrderBy(x => x.Route.ViewModel, System.StringComparer.Ordinal).ToList();
        foreach (var sameName in sortedRoutes.GroupBy(x => x.Route.Name).Where(x => x.Count() > 1))
        {
            var first = sameName.First();
            foreach (var (route, location) in sameName.Skip(1))
            {
                context.ReportDiagnostic(Diagnostic.Create(Diagnostics.DuplicateRouteName, location, route.Name, first.Route.ViewModelName));
            }
        }

        if (!ViewFinder.IsEnabled(symbols))
        {
            return;
        }

        var attributeLocation = NavigationSymbols.FindAttribute(context.Compilation.Assembly, symbols.ViewsByConvention)?.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken).GetLocation();
        var viewModels = ReferencedRoutes.Find(context.Compilation, context.CancellationToken)
            .SelectMany(x => x.WithoutView)
            .Select(x => (Names.Full(x), x.Name, attributeLocation))
            .Concat(sortedRoutes.Where(x => x.Route.View == null).Select(x => (x.Route.ViewModel, x.Route.ViewModelName, x.Location)));
        foreach (var view in ViewFinder.Find(viewModels, [], symbols, context.ReportDiagnostic, context.CancellationToken))
        {
            _ = view;
        }
    }
}
