namespace Metanui.Ui.Generators.Tests;

/// <summary>What the generator and its analyzer report instead of emitting code that runs wrong.</summary>
public sealed class DiagnosticTests
{
    private const string Items = """
        public sealed partial class Sample
        {
            private readonly Signal<System.Collections.Generic.IReadOnlyList<string>> _items =
                Reactivity.Signal<System.Collections.Generic.IReadOnlyList<string>>([]);

            private readonly Signal<bool> _on = Reactivity.Signal(false);
        }

        """;

    [Test]
    [Arguments("for (var index = 0; index < 2; index++) { Label(\"row\"); }")]
    [Arguments("try { Label(\"t\"); } finally { }")]
    [Arguments("{ Label(\"block\"); }")]
    [Arguments("foreach (var (name, size) in new[] { (\"a\", 1) }) { Label(name); }")]
    public async Task AStatementThatBuildsNodesButIsNotReadIsMui0001(string statement)
    {
        await AssertReports(Component(statement), "MUI0001");
    }

    [Test]
    public async Task AnUnnamedOrUnknownComponentArgumentIsMui0002()
    {
        var badge = """
            public sealed class Badge : Component<Badge>
            {
                public string Label { get; set; } = "";

                public override void Build() { }
            }

            """;

        await AssertReports(
            badge + Component("""Badge("x"); Badge(color: "red");"""),
            "MUI0002",
            "MUI0002"
        );
    }

    [Test]
    public async Task ANonPartialComponentOrContainerIsMui0003()
    {
        await AssertReports(
            """
            public sealed class Plain : Component<Plain>
            {
                [Ignore]
                protected override void Render() => Label("x");

                public override void Build() { }
            }

            public static class Outer
            {
                public sealed partial class Inner : Component<Inner>
                {
                    [Ignore]
                    protected override void Render() => Label("x");

                    public override void Build() { }
                }
            }
            """,
            "MUI0003",
            "MUI0003"
        );
    }

    [Test]
    public async Task ARenderWithoutIgnoreIsMui0004()
    {
        await AssertReports(
            """
            public sealed partial class Leaky : Component<Leaky>
            {
                protected override void Render() => Label("x");

                public override void Build() { }
            }
            """,
            "MUI0004"
        );
    }

    [Test]
    [Arguments("Box(box => Show(() => true, () => Label(\"x\")));")]
    [Arguments("System.Action later = () => Label(\"x\");")]
    [Arguments("System.Action<string> show = Label;")]
    public async Task ARenderOnlyCallInCodeCopiedAsWrittenIsMui0005(string statement)
    {
        await AssertReports(Component(statement), "MUI0005");
    }

    [Test]
    [Arguments("var keyed = _items.Value.KeyedBy(item => item);")]
    [Arguments("_items.Value.KeyedBy(item => item);")]
    public async Task KeyedByOutsideAForeachSourceIsMui0006(string statement)
    {
        await AssertReports(Items + Component(statement), "MUI0006");
    }

    [Test]
    public async Task ARenderOnlyCallOutsideRenderIsMui0007()
    {
        var diagnostics = await GeneratorHarness.Analyze(
            Component("""Label("inside");""")
                + """

                public static class Elsewhere
                {
                    public static void Build() => Label("outside");

                    public static System.Action<string> Later() => Label;
                }
                """
        );

        await Assert
            .That(diagnostics.Select(diagnostic => diagnostic.Id))
            .IsEquivalentTo(["MUI0007", "MUI0007"]);
    }

    [Test]
    [Arguments("foreach (var item in _items.Value) { if (item == \"\") continue; Label(item); }")]
    [Arguments("if (_on.Value) { Label(\"on\"); return; }")]
    public async Task AJumpOutOfALiftedBodyIsMui0008(string statement)
    {
        await AssertReports(Items + Component(statement), "MUI0008");
    }

    [Test]
    public async Task AJumpInsideNestedLiftedBodiesIsReportedOnce()
    {
        await AssertReports(
            Items + Component("if (_on.Value) { if (_on.Value) { Label(\"x\"); return; } }"),
            "MUI0008"
        );
    }

    [Test]
    public async Task AComponentCallingItselfIsMui0009()
    {
        await AssertReports(
            """
            public sealed partial class Tree : Component<Tree>
            {
                public int Depth { get; set; }

                [Ignore]
                protected override void Render() => Tree(depth: Depth + 1);
            }
            """,
            "MUI0009"
        );
    }

    [Test]
    public async Task AGenericComponentCallIsMui0010()
    {
        await AssertReports(
            """
            public sealed class Pick<T> : Component<Pick<T>>
            {
                public override void Build() { }
            }

            """ + Component("Pick();"),
            "MUI0010"
        );
    }

    [Test]
    public async Task AForeachOverAnEnumerableIsMui0011()
    {
        await AssertReports(
            Items
                + Component(
                    "foreach (var item in System.Linq.Enumerable.Where(_items.Value, item => item != \"\")) { Label(item); }"
                ),
            "MUI0011"
        );
    }

    [Test]
    public async Task AnExplicitlyTypedForeachVariableThatConvertsIsMui0013()
    {
        await AssertReports(
            Component(
                "int[] numbers = [3];\nforeach (double half in numbers) { Label($\"{half / 2}\"); }"
            ),
            "MUI0013"
        );
    }

    [Test]
    public async Task ANullableItemWithoutAKeyIsMui0014()
    {
        await AssertReports(
            Component(
                "string?[] names = [null];\nforeach (var name in names) { Label(name ?? \"\"); }"
            ),
            "MUI0014"
        );
    }

    [Test]
    public async Task APreprocessorDirectiveInRenderIsMui0012()
    {
        await AssertReports(Component("#if DEBUG\nLabel(\"debug\");\n#endif"), "MUI0012");
    }

    private static async Task AssertReports(string source, params string[] ids)
    {
        var run = GeneratorHarness.Run(source);

        await Assert.That(run.DiagnosticIds).IsEquivalentTo(ids);
    }

    private static string Component(string render) => $$"""
        public sealed partial class Sample : Component<Sample>
        {
            [Ignore]
            protected override void Render()
            {
                {{render}}
            }
        }
        """;
}
