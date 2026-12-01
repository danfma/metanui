namespace Metanui.Ui.Generators.Tests;

/// <summary>Node chains and <c>using</c> scopes in <c>Render</c> (0003), rewritten into the builder form.</summary>
public sealed class FluentNodeTests
{
    private const string View = "global::Metanui.Ui.View";

    private const string State = """
        public sealed partial class Sample
        {
            private readonly Signal<int> _count = Reactivity.Signal(0);

            private readonly Signal<string> _name = Reactivity.Signal("a");

            private readonly Computed<string> _title = Reactivity.Computed(() => "t");

            private static string Format(int value) => $"{value}";

            private void Pick() { }
        }

        """;

    [Test]
    public async Task AScopeEmitsTheSameBuildAsTheBuilderLambda()
    {
        var fluent = GeneratorHarness.Run(
            State
                + Component(
                    """
                    using (var box = Box().ClassName("row"))
                    {
                        Label("x");
                        box.Text($"{_count.Value}");
                    }
                    """
                )
        );

        var lambda = GeneratorHarness.Run(
            State
                + Component(
                    """
                    Box(box =>
                    {
                        box.ClassName = "row";
                        Label("x");
                        box.Text = $"{_count.Value}";
                    });
                    """
                )
        );

        await AssertCompiles(fluent);
        await AssertCompiles(lambda);
        await Assert.That(fluent.Generated).IsEqualTo(lambda.Generated);
    }

    [Test]
    public async Task EachValueFormBindsAsDeclared()
    {
        var run = GeneratorHarness.Run(
            State
                + Component(
                    """
                    Box().ClassName("static").Text($"{_count.Value}");
                    Box().Text(_name).ClassName(_title);
                    Box().Text(() => Format(_count.Value));
                    System.Func<string> read = () => "r";
                    Box().Text(read);
                    """
                )
        );

        await AssertCompiles(run);

        await Assert
            .That(run.Code)
            .Contains(
                GeneratorRun.Trimmed(
                    $$"""
                    Box(__scope0 =>
                    {
                    __scope0.ClassName = "static";
                    {{View}}.Bind(() => __scope0.Text = $"{_count.Value}");
                    });
                    Box(__scope1 =>
                    {
                    {{View}}.Bind(() => __scope1.Text = _name.Value);
                    {{View}}.Bind(() => __scope1.ClassName = _title.Value);
                    });
                    Box(__scope2 =>
                    {
                    {{View}}.Bind(() => __scope2.Text = Format(_count.Value));
                    });
                    System.Func<string> read = () => "r";
                    Box(__scope3 =>
                    {
                    {{View}}.Bind(() => __scope3.Text = read());
                    });
                    """
                )
            );
    }

    [Test]
    public async Task AnEventModifierCallsItsExtensionOnTheElement()
    {
        var run = GeneratorHarness.Run(
            State
                + Component(
                    """
                    using (Box().OnPick(Pick))
                    {
                        Label("child");
                    }
                    """
                )
        );

        await AssertCompiles(run);

        await Assert
            .That(run.Code)
            .Contains(
                GeneratorRun.Trimmed(
                    $$"""
                    Box(__scope0 =>
                    {
                    global::ElementEvents.OnPick(__scope0, Pick);
                    Label(__node0 => {{View}}.Text("child"));
                    });
                    """
                )
            );
    }

    [Test]
    public async Task ModifiersOnTheScopeVariableAndNestedScopesKeepTheirElements()
    {
        var run = GeneratorHarness.Run(
            State
                + Component(
                    """
                    using (var outer = Box())
                    {
                        using (var inner = Box().ClassName("inner"))
                        {
                            outer.ClassName("outer");
                            inner.Text(_name);
                        }
                    }
                    """
                )
        );

        await AssertCompiles(run);

        await Assert
            .That(run.Code)
            .Contains(
                GeneratorRun.Trimmed(
                    $$"""
                    Box(outer =>
                    {
                    Box(inner =>
                    {
                    inner.ClassName = "inner";
                    outer.ClassName = "outer";
                    {{View}}.Bind(() => inner.Text = _name.Value);
                    });
                    });
                    """
                )
            );
    }

    [Test]
    public async Task AnEventWithNoArgumentPassesOnlyTheElement()
    {
        var run = GeneratorHarness.Run(State + Component("Box().OnReady();"));

        await AssertCompiles(run);
        await Assert.That(run.Code).Contains("global::ElementEvents.OnReady(__scope0);");
    }

    [Test]
    public async Task AReaderOrCellThatIsNotANameIsEvaluatedOnceBeforeItsBinding()
    {
        var run = GeneratorHarness.Run(
            State
                + Component(
                    """
                    Box().Text(() => { return Format(_count.Value); });
                    Box().Text(Reactivity.Computed(() => Format(_count.Value)));
                    """
                )
        );

        await AssertCompiles(run);

        await Assert
            .That(run.Code)
            .Contains(
                GeneratorRun.Trimmed(
                    $$"""
                    Box(__scope0 =>
                    {
                    global::System.Func<string> __value0 = () => { return Format(_count.Value); };
                    {{View}}.Bind(() => __scope0.Text = __value0());
                    });
                    Box(__scope1 =>
                    {
                    global::Metanui.Reactive.IReadable<string> __value1 = Reactivity.Computed(() => Format(_count.Value));
                    {{View}}.Bind(() => __scope1.Text = __value1.Value);
                    });
                    """
                )
            );
    }

    [Test]
    public async Task AModifierOnlyIfOrForeachOnAScopeIsRead()
    {
        var run = GeneratorHarness.Run(
            State
                + Component(
                    """
                    using (var row = Box())
                    {
                        if (_count.Value > 0)
                        {
                            row.ClassName("on");
                        }
                    }
                    """
                )
        );

        await AssertCompiles(run);

        await Assert
            .That(run.Code)
            .Contains(
                GeneratorRun.Trimmed(
                    $$"""
                    {{View}}.Show(() => _count.Value > 0, () =>
                    {
                    row.ClassName = "on";
                    });
                    """
                )
            );
    }

    [Test]
    public async Task ASignalOfANonNullableTypeFitsANullableModifier()
    {
        // IReadable<out T> is covariant: a Signal<string> is an IReadable<string?>, with no CS8620.
        var run = GeneratorHarness.Run(State + Component("Box().Title(_name);"));

        await AssertCompiles(run);
        await Assert.That(run.Code).Contains($"{View}.Bind(() => __scope0.Title = _name.Value);");
    }

    [Test]
    public async Task NullPicksThePlainValueForm()
    {
        var run = GeneratorHarness.Run(State + Component("Box().Title(null);"));

        await AssertCompiles(run);
        await Assert.That(run.Code).Contains("__scope0.Title = null;");
    }

    [Test]
    public async Task AChainOverAPlatformReferencedAsMetadataCompiles()
    {
        var run = GeneratorHarness.RunOverPlatformImage(
            State
                + Component(
                    "using (var row = Box().ClassName(\"r\").OnPick(Pick)) { row.Text(_name); }"
                )
        );

        await AssertCompiles(run);
        await Assert.That(run.Code).Contains("global::ElementEvents.OnPick(row, Pick);");
    }

    [Test]
    public async Task AScopeVariableUsedAsAValueIsMui0017()
    {
        await AssertReportsOnly(
            "using (var box = Box()) { System.Console.WriteLine(box); }",
            "MUI0017"
        );
    }

    [Test]
    public async Task ANodeInAUsingDeclarationIsMui0018()
    {
        await AssertReportsOnly("using var box = Box();", "MUI0018");
    }

    [Test]
    public async Task AChainInALambdaTheGeneratorDoesNotReadIsMui0005()
    {
        // The Show lambda is copied as written, so the chain inside it would throw.
        await AssertReportsOnly(
            "Box(box => Show(() => true, () => Box().ClassName(\"x\")));",
            "MUI0005",
            "MUI0005"
        );
    }

    private static async Task AssertReportsOnly(string statement, params string[] ids)
    {
        var run = GeneratorHarness.Run(State + Component(statement));

        await Assert.That(run.DiagnosticIds).IsEquivalentTo(ids);
    }

    private static async Task AssertCompiles(GeneratorRun run)
    {
        await Assert.That(run.DiagnosticIds).IsEmpty();
        await Assert.That(run.CompileErrors).IsEmpty();
        await Assert.That(run.GeneratedProblems).IsEmpty();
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
