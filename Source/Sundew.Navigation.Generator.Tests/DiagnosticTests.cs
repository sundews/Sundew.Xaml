// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DiagnosticTests.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.Navigation.Generator.Tests;

using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Sundew.Navigation.Generator.Tests.Compiler;

public class DiagnosticTests
{
    [Test]
    [Arguments("public class A { [Persist] public int B { get; set; } }", "SNV0001", "'A' cannot get generated members: it is not partial")]
    [Arguments("public class O { public partial class A { [Persist] public int B { get; set; } } }", "SNV0001", "it is inside 'O', which is not partial")]
    [Arguments("public partial struct A { [Persist] public int B { get; set; } }", "SNV0001", "only a class can have persisted state")]
    [Arguments("[RouteParameters] public record A(int B);", "SNV0001", "it is not partial")]
    [Arguments("[RouteParameters] public abstract partial record A(int B);", "SNV0001", "it is abstract or static")]
    [Arguments("public partial class A { [Persist] public object? B { get; set; } }", "SNV0002", "'B' cannot be written to the history: 'object' is not a type")]
    [Arguments("public partial class A { [Persist] public Uri[]? B { get; set; } }", "SNV0002", "its items are of the type 'Uri'")]
    [Arguments("public partial class A { [Persist] public List<C> B { get; set; } = new(); } public partial class C { [Persist] public int D { get; set; } }", "SNV0002", "have to be created before their state is restored")]
    [Arguments("public partial class A { [Persist] public Dictionary<DayOfWeek, int>? B { get; set; } }", "SNV0002", "its keys are of the type 'DayOfWeek'")]
    [Arguments("public partial class A { [Persist] public Dictionary<int, DayOfWeek>? B { get; set; } }", "SNV0002", "its values are of the type 'DayOfWeek'")]
    [Arguments("[RouteParameters] public partial record A(object B);", "SNV0002", "'B' cannot be written")]
    [Arguments("[RouteParameters] public partial record A(int[,] B);", "SNV0002", "a list of the type 'int[*,*]' cannot be made")]
    [Arguments("public partial class A { [Persist] public int B { get; } }", "SNV0003", "'B' cannot be restored: it has no setter")]
    [Arguments("public partial class A { [Persist] public int B { get; init; } }", "SNV0003", "it can only be set while the object is created")]
    [Arguments("public partial class A { [Persist] private readonly int b = 1; public int C => this.b; }", "SNV0003", "it is read-only")]
    [Arguments("public partial class A { [Persist] public static int B { get; set; } }", "SNV0003", "it is static")]
    [Arguments("public partial class A { [Persist] public int[] B { get; } = []; }", "SNV0003", "it has no setter")]
    [Arguments("public partial class A { [Persist] public System.Collections.ObjectModel.ReadOnlyCollection<int> B { get; } = new([]); }", "SNV0003", "it has no setter")]
    [Arguments("public partial class A { [Persist] public System.Collections.Immutable.ImmutableList<int> B { get; } = []; }", "SNV0003", "it has no setter")]
    [Arguments("public partial class A { [Persist] public LinkedList<int> B { get; set; } = new(); }", "SNV0002", "a list of the type 'LinkedList<int>' cannot be made")]
    [Arguments("public partial class A { [Persist] public System.Collections.ObjectModel.ReadOnlyDictionary<int, int> B { get; } = new(new Dictionary<int, int>()); }", "SNV0002", "a dictionary of the type 'ReadOnlyDictionary<int, int>' cannot be made")]
    [Arguments("public partial class A { [Persist] public L B { get; } = new(); } public class L : ICollection<int> { public int Count => 0; public bool IsReadOnly => false; public void Add(int item) { } void ICollection<int>.Clear() { } public bool Contains(int item) => false; public void CopyTo(int[] array, int arrayIndex) { } public bool Remove(int item) => false; public IEnumerator<int> GetEnumerator() => throw new Exception(); System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => throw new Exception(); }", "SNV0003", "it has no setter")]
    [Arguments("public partial class A { [Persist] public IReadOnlyDictionary<int, int> B { get; } = new Dictionary<int, int>(); }", "SNV0003", "it has no setter")]
    [Arguments("public partial class A : IStateContributor { [Persist] public int B { get; set; } public void CaptureState(ValueIdBuilder state) { } public void RestoreState(ValueId state, IFormatProvider formatProvider) { } }", "SNV0004", "it has [Persist] members and also implements")]
    [Arguments("public class O : IStateContributor { public void CaptureState(ValueIdBuilder state) { } public void RestoreState(ValueId state, IFormatProvider formatProvider) { } } public partial class A : O { [Persist] public int B { get; set; } }", "SNV0004", "its base type 'O' implements IStateContributor with methods that are not public and virtual")]
    [Arguments("[RouteParameters] public partial record A(int B) { public static A From(A value, ValueId valueId, IFormatProvider? formatProvider) => value; }", "SNV0004", "it has [RouteParameters] and also implements")]
    [Arguments("[RouteParameters] public partial class A(int b) { public int C => b; }", "SNV0005", "the constructor parameter 'b'")]
    [Arguments("[Route(\"a\")] public class A;", "SNV0006", "it does not implement IRoutable")]
    [Arguments("[Route(\"a\")] public abstract class A : IRoutable;", "SNV0006", "it is abstract or static")]
    [Arguments("[Route(\"a\")] public class A<T> : IRoutable;", "SNV0006", "it is generic")]
    [Arguments("public class O { [Route(\"a\")] private class A : IRoutable; }", "SNV0006", "generated code cannot access it")]
    [Arguments("[Route(\"a b\")] public class A : IRoutable;", "SNV0007", "'a b' is not a valid name")]
    [Arguments("[Route(\"\")] public class A : IRoutable;", "SNV0007", "'' is not a valid name")]
    [Arguments("[Route(\"a\")] public class A : IRoutable; [Route(\"a\")] public class B : IRoutable;", "SNV0008", "The route name 'a' is also used by 'A'")]
    [Arguments("[Route(\"a\")] public class A(string b) : IRoutable { public string B => b; }", "SNV0009", "the parameter 'b' of the type 'string' is not a service")]
    [Arguments("[Route(\"a\")] public class A(int b) : IRoutable { public int B => b; }", "SNV0009", "the parameter 'b' of the type 'int' is not a service")]
    [Arguments("[Route(\"a\")] public class A(P b) : IRoutable { public P B => b; } [RouteParameters] public partial record P(int C);", "SNV0009", "the parameter 'b' of the type 'P' is not a service")]
    [Arguments("[Route(\"a\")] public class A([FromKeyedServices] IDisposable b) : IRoutable { public IDisposable B => b; } public class FromKeyedServicesAttribute : Attribute;", "SNV0009", "the parameter 'b' is a keyed service")]
    [Arguments("[Route(\"a\")] public class A : IRoutable { private A() { } }", "SNV0009", "it has no constructor that can be called")]
    [Arguments("[Route(\"a\")] public class A : IRoutable { public A(IDisposable b) { } public A(ICloneable b) { } }", "SNV0009", "more than one constructor with 1 parameters")]
    [Arguments("[Route(\"a\")] public class A : IRoutable { public required int B { get; set; } }", "SNV0009", "it has required members")]
    [Arguments("[Route(\"a\")] public class A : IRoutable<P>; [RouteParameters] public partial record P(int C);", "SNV0010", "The constructor of 'A' does not take 'P'")]
    [Arguments("[Route(\"a\")] public class A(P b) : IRoutable<P> { public P B => b; } public record P(int C) : IValueIdentifiable<P> { public ValueId Id => throw new Exception(); public static P From(P value, ValueId valueId, IFormatProvider? formatProvider) => value; }", "SNV0011", "'A' needs an initial value of 'P'")]
    [Arguments("[Route(\"a\", View = typeof(V))] public class A : IRoutable; public class V(int b) { public int B => b; }", "SNV0012", "The view 'V' cannot be created: the parameter 'b'")]
    [Arguments("[Route(\"a\", View = typeof(V))] public class A : IRoutable; public abstract class V;", "SNV0012", "it is not a class that can be created")]
    [Arguments("[assembly: ViewsByConvention] [Route(\"a\")] public class AViewModel : IRoutable;", "SNV0013", "There is no view for 'AViewModel'; name one 'AView'")]
    [Arguments("[assembly: ViewsByConvention] [Route(\"a\")] public class AViewModel : IRoutable; namespace B { public class AView; } namespace C { public class AView; }", "SNV0013", "There are 2 views for 'AViewModel'")]
    [Arguments("[Route(\"a\")] public class A(INavigator n, P p) : IRoutable<P, P> { public async Task B() => await n.NavigateForResultAsync<A, P, P>(p); } [RouteParameters] public partial record P(int C);", "SNV0014", "'A' does not implement 'IResultReceiver<P>'")]
    [Arguments("[Route(\"a\")] public class A(INavigator n, P p) : IRoutable<P, P> { public async Task B() => await n.ShowDialogAsync<A, P, P>(p); } [RouteParameters] public partial record P(int C);", "SNV0014", "'A' does not implement 'IResultReceiver<P>'")]
    [Arguments("public partial class A { [field: Persist] public int B { get; set; } }", "SNV0015", "[field: Persist] is not seen")]
    public async Task Analyze_When_CodeHasAMistake_Then_ItShouldBeReportedOnce(string source, string id, string message)
    {
        var (reported, _) = await TestCompiler.Analyze(TestCompiler.CreateCompilation(source));

        reported.Should().ContainSingle(string.Join(" ", reported)).Which.Id.Should().Be(id);
        reported.Single().GetMessage().Should().Contain(message);
        reported.Single().Location.IsInSource.Should().BeTrue();
    }

    [Test]
    [Arguments("public partial class A { [property: Persist] private int b; }")]
    public async Task Analyze_When_PersistIsMeantForAPropertyOfAnotherGenerator_Then_ItShouldBeReported(string source)
    {
        var (reported, _) = await TestCompiler.Analyze(TestCompiler.CreateCompilation(source));

        reported.Should().ContainSingle().Which.Id.Should().Be("SNV0015");
    }

    [Test]
    [Arguments("[Route(\"a\")] public class A(INavigator n, P p) : IRoutable<P, P>, IResultReceiver<P> { public async Task B() => await n.ShowDialogAsync<A, P, P>(p); public void OnResult(ResultRequest request, P result) { } } [RouteParameters] public partial record P(int C);")]
    [Arguments("public class O { public class A(INavigator n, P p) { public async Task B() => await n.ShowDialogAsync<C, P, P>(p); } } [Route(\"c\")] public class C(P p) : IRoutable<P, P> { public P P => p; } [RouteParameters] public partial record P(int C);")]
    [Arguments("[Route(\"a\", CustomFactory = true)] public class A(string b) : IRoutable { public string B => b; }")]
    [Arguments("[Route(\"a\")] public class A : IRoutable { public A() { } public A(IDisposable b) { } }")]
    [Arguments("[Route(\"a\")] public class A(P b) : IRoutable<P> { public P B => b; } public record P(int C) : IValueIdentifiable<P> { public static P Default { get; } = new(0); public ValueId Id => throw new Exception(); public static P From(P value, ValueId valueId, IFormatProvider? formatProvider) => value; }")]
    [Arguments("public partial class O<T> { public partial class A<U> : IStateContributor { [Persist] public int B { get; private set; } } }")]
    [Arguments("public abstract class O : IStateContributor { public abstract void CaptureState(ValueIdBuilder state); public abstract void RestoreState(ValueId state, IFormatProvider formatProvider); } public partial class A : O { [Persist] public int B { get; set; } } public sealed partial class C : A { [Persist] public int D { get; set; } }")]
    [Arguments("[RouteParameters] public partial record A(int Id, int Value, int value2, int[] Options); [RouteParameters] public sealed partial record B(int Id, int Value, int value2, int[] Options, string @class) : A(Id, Value, value2, Options);")]
    [Arguments("[RouteParameters] public partial class A { public int B { get; set; } public required string C { get; set; } public int D => 1; public static int E { get; set; } }")]
    [Arguments("public partial class A { [Persist] public System.Collections.Immutable.ImmutableList<int> B { get; set; } = []; [Persist] public System.Collections.Concurrent.ConcurrentDictionary<int, int> C { get; } = new(); [Persist] public SortedSet<int> D { get; } = new(); }")]
    [Arguments("namespace @namespace.@class { public partial class @event { [Persist] public int @int { get; set; } } }")]
    [Arguments("public partial class A { [Persist] public System.Collections.Immutable.ImmutableArray<int>? B { get; set; } [Persist] public IDictionary<string, int>? C { get; set; } [Persist] public ICollection<int> D { get; } = new List<int>(); [Persist] public SortedDictionary<int, int> E { get; } = new(); }")]
    public async Task Analyze_When_CodeIsFine_Then_NothingShouldBeReportedAndItShouldCompile(string source)
    {
        var (reported, compilerErrors) = await TestCompiler.Analyze(TestCompiler.CreateCompilation(source));

        reported.Should().BeEmpty();
        compilerErrors.Should().BeEmpty();
    }

    [Test]
    public void Generate_When_ThereAreSeveralConstructors_Then_TheOneWithTheMostParametersShouldBeCalled()
    {
        var compilation = TestCompiler.CreateCompilation("[Route(\"a\")] public class A : IRoutable { public A() { } public A(IDisposable b, INavigator c) { } public A(IDisposable b) { } }");

        var routes = TestCompiler.GetGeneratedFiles(compilation)["Routes.g.cs"];

        routes.Should().Contain("new global::A(b: ").And.Contain("c: scope.Navigator)");
    }

    [Test]
    public async Task Analyze_When_ProjectDoesNotUseNavigation_Then_NothingShouldHappen()
    {
        var compilation = TestCompiler.CreateCompilation("public class A;");
        compilation = compilation.WithReferences(compilation.References.Where(x => x.Display?.Contains("Sundew") != true)).RemoveSyntaxTrees(compilation.SyntaxTrees[0]);

        var (reported, compilerErrors) = await TestCompiler.Analyze(compilation);

        reported.Should().BeEmpty();
        compilerErrors.Should().BeEmpty();
        TestCompiler.GetGeneratedFiles(compilation).Keys.Should().NotContain(x => x.Contains("Navigation"));
    }
}
