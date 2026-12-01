using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Metanui.Ui.Generators.Tests;

/// <summary>The fluent node surface generated for a <c>[RenderNodes]</c> factory class.</summary>
public sealed class NodeSurfaceTests
{
    private const string Widgets = """
        public sealed class Widget
        {
            public int Size { get; set; }
        }

        [Metanui.Ui.RenderNodes]
        public static partial class Widgets
        {
            public static void Gauge(System.Action<Widget> build) { }
        }
        """;

    [Test]
    public async Task APropertyGetsAModifierInEachValueFormWithThePlainValuePreferred()
    {
        var code = Surface();

        await Assert
            .That(code)
            .Contains("public interface ElementNode : global::System.IDisposable");

        await Assert
            .That(code)
            .Contains(
                "global::System.Runtime.CompilerServices.OverloadResolutionPriority(1)]\nElementNode Text(string value);"
            );

        await Assert
            .That(code)
            .Contains("ElementNode Text(global::Metanui.Reactive.IReadable<string> value);");

        await Assert
            .That(code)
            .DoesNotContain("ElementNode Text(global::Metanui.Reactive.Signal<string> value);");
        await Assert.That(code).Contains("ElementNode Text(global::System.Func<string> value);");
        await Assert.That(code).Contains("ElementNode Title(string? value);");
    }

    [Test]
    public async Task AnInitOnlyStaticOrIndexerPropertyGetsNoModifier()
    {
        var code = Surface();

        await Assert.That(code).DoesNotContain("ElementNode Id(");
        await Assert.That(code).DoesNotContain("ElementNode Theme(");
        await Assert.That(code).DoesNotContain("ElementNode this[");
    }

    [Test]
    public async Task AnEventExtensionGetsAModifierWithoutTheElementParameter()
    {
        var code = Surface();

        await Assert
            .That(code)
            .Contains(
                "global::Metanui.Ui.NodeModifier(global::Metanui.Ui.NodeModifierKind.Event, \"global::ElementEvents.OnPick\")]\nElementNode OnPick(global::System.Action handler);"
            );

        await Assert.That(code).Contains("ElementNode OnReady();");
        await Assert.That(code).DoesNotContain("ElementNode On(");
    }

    [Test]
    public async Task AFactoryGetsANoArgumentNodeFactory()
    {
        await Assert
            .That(Surface())
            .Contains(
                "public static ElementNode Box() => throw new global::Metanui.Ui.RenderOnlyException();"
            );
    }

    [Test]
    public async Task TheSurfaceCompilesWithNoWarning()
    {
        var problems = GeneratorHarness
            .Compile()
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning)
            .Select(diagnostic => diagnostic.ToString());

        await Assert.That(problems).IsEmpty();
    }

    [Test]
    [Arguments(
        "public static class Plain { public static void Box(System.Action<Element> build) { } }"
    )]
    [Arguments(
        "public static class Outer { [Metanui.Ui.RenderNodes] public static partial class Inner { } }"
    )]
    public async Task AFactoryClassThatCannotHoldTheFactoriesIsMui0015(string source)
    {
        var marked = source.StartsWith("public static class Plain")
            ? "[Metanui.Ui.RenderNodes]\n" + source
            : source;

        var (_, diagnostics) = Generate(
            GeneratorHarness.CompileWithoutSurface(Parse(marked, "Plain.cs"))
        );

        await Assert.That(diagnostics).IsEquivalentTo(["MUI0015"]);
    }

    [Test]
    public async Task AnExtensionThatRepeatsAPropertyModifierIsMui0019AndLeftOut()
    {
        var clash =
            "public static class Clashes { public static void Text(this Element element, string value) { } }";

        var (code, diagnostics) = Generate(
            GeneratorHarness.CompileWithoutSurface(Parse(clash, "Clashes.cs"))
        );

        await Assert.That(diagnostics).IsEquivalentTo(["MUI0019"]);

        var compiles = GeneratorHarness
            .CompileWithoutSurface(
                Parse(clash, "Clashes.cs"),
                CSharpSyntaxTree.ParseText(code, GeneratorHarness.ParseOptions)
            )
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

        await Assert.That(compiles.Select(error => error.ToString())).IsEmpty();
    }

    [Test]
    public async Task AnElementTypeWhoseNodeNameRepeatsIsMui0019AndLosesItsFactory()
    {
        var mixed = """
            namespace Ghost
            {
                public sealed class Element
                {
                    public bool Hidden { get; set; }
                }
            }

            [Metanui.Ui.RenderNodes]
            public static partial class Mixed
            {
                public static void Plain(System.Action<Element> build) { }

                public static void Odd(System.Action<Ghost.Element> build) { }
            }
            """;

        var (code, diagnostics) = Generate(
            GeneratorHarness.CompileWithoutSurface(Parse(mixed, "Mixed.cs"))
        );

        await Assert.That(diagnostics).IsEquivalentTo(["MUI0019"]);
        await Assert.That(code).Contains("public static ElementNode Plain()");
        await Assert.That(code).DoesNotContain("Odd()");
    }

    [Test]
    public async Task AnUnrelatedEditEmitsNothingNew()
    {
        var notes = Parse("public static class Notes { }", "Notes.cs");

        var reasons = Rerun(
            notes,
            Parse("public static class Notes { public const int Count = 1; }", "Notes.cs")
        );

        await Assert.That(reasons).IsNotEmpty();
        await Assert.That(reasons).DoesNotContain(IncrementalStepRunReason.Modified);
        await Assert.That(reasons).DoesNotContain(IncrementalStepRunReason.New);
    }

    [Test]
    public async Task AnEditToAnElementTypeUpdatesItsNode()
    {
        var widgets = Parse(Widgets, "Widgets.cs");
        var edited = Parse(
            Widgets.Replace(
                "public int Size",
                "public bool Lit { get; set; }\n\n    public int Size"
            ),
            "Widgets.cs"
        );

        var compilation = GeneratorHarness.CompileWithoutSurface(widgets);
        var driver = SurfaceDriver().RunGenerators(compilation);
        var rerun = driver
            .RunGenerators(compilation.ReplaceSyntaxTree(widgets, edited))
            .GetRunResult();

        await Assert.That(StepReasons(rerun)).Contains(IncrementalStepRunReason.Modified);
        await Assert
            .That(string.Join("\n", rerun.GeneratedTrees.Select(tree => tree.ToString())))
            .Contains("WidgetNode Lit(bool value);");
    }

    private static string Surface() =>
        GeneratorRun.Trimmed(Generate(GeneratorHarness.CompileWithoutSurface()).Surface);

    private static List<IncrementalStepRunReason> Rerun(SyntaxTree before, SyntaxTree after)
    {
        var compilation = GeneratorHarness.CompileWithoutSurface(before);
        var driver = SurfaceDriver().RunGenerators(compilation);

        return StepReasons(
            driver.RunGenerators(compilation.ReplaceSyntaxTree(before, after)).GetRunResult()
        );
    }

    private static List<IncrementalStepRunReason> StepReasons(GeneratorDriverRunResult result) =>
        [
            .. result
                .Results.Single()
                .TrackedSteps[NodeSurfaceGenerator.SurfaceUnitsStep]
                .SelectMany(step => step.Outputs)
                .Select(output => output.Reason),
        ];

    private static (string Surface, IEnumerable<string> Diagnostics) Generate(
        Compilation compilation
    )
    {
        var result = SurfaceDriver().RunGenerators(compilation).GetRunResult();

        return (
            string.Join("\n", result.GeneratedTrees.Select(tree => tree.ToString())),
            result.Diagnostics.Select(diagnostic => diagnostic.Id)
        );
    }

    private static SyntaxTree Parse(string source, string path) =>
        CSharpSyntaxTree.ParseText(source, GeneratorHarness.ParseOptions, path);

    private static GeneratorDriver SurfaceDriver() =>
        CSharpGeneratorDriver.Create(
            [new NodeSurfaceGenerator().AsSourceGenerator()],
            parseOptions: GeneratorHarness.ParseOptions,
            driverOptions: new GeneratorDriverOptions(
                IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true
            )
        );
}

/// <summary>The generator mirrors <c>Metanui.Ui.NodeModifierKind</c> by member name; the two must list the same names.</summary>
public sealed class NodeModifierKindMirrorTests
{
    [Test]
    public async Task TheMirrorListsTheRuntimeKinds()
    {
        var mirror = typeof(RenderGenerator).Assembly.GetType(
            "Metanui.Ui.Generators.Symbols.NodeModifierKind"
        )!;

        await Assert
            .That(Enum.GetNames(mirror))
            .IsEquivalentTo(Enum.GetNames<Metanui.Ui.NodeModifierKind>());
    }
}
