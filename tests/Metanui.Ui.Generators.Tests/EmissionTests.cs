namespace Metanui.Ui.Generators.Tests;

/// <summary>What the generator emits for each form a <c>Render</c> can take; every output must compile.</summary>
public sealed class EmissionTests
{
    private const string View = "global::Metanui.Ui.View";

    private const string Card = """
        public sealed class Card : Component<Card>
        {
            public Prop<string> Title { get; set; } = "";

            public System.Action? OnClose { get; set; }

            public override void Build() { }
        }

        """;

    [Test]
    public async Task StaticValuesAreWrittenOnceAndDynamicOnesAreBound()
    {
        var run = GeneratorHarness.Run(
            """
            public sealed partial class Hello : Component<Hello>
            {
                private readonly Signal<int> _count = Reactivity.Signal(0);

                [Ignore]
                protected override void Render()
                {
                    var greeting = "hi";

                    Box(box =>
                    {
                        box.ClassName = greeting;
                        box.Text = $"{_count.Value}";
                        Label("static");
                        Label($"Count: {_count.Value}");
                        Text("plain");
                        Text($"{_count.Value}");
                    });
                }
            }
            """
        );

        await AssertCompilesAndEmits(
            run,
            $$"""
            public override void Build()
            {
            var greeting = "hi";
            Box(box =>
            {
            box.ClassName = greeting;
            {{View}}.Bind(() => box.Text = $"{_count.Value}");
            Label(__node0 => {{View}}.Text("static"));
            Label(__node1 => {{View}}.Text(() => $"Count: {_count.Value}"));
            {{View}}.Text("plain");
            {{View}}.Text(() => $"{_count.Value}");
            });
            }
            """
        );
    }

    [Test]
    public async Task OnlyAWriteToAnElementPropertyBecomesABinding()
    {
        var run = GeneratorHarness.Run(
            """
            public sealed partial class Snapshot : Component<Snapshot>
            {
                private readonly Signal<int> _count = Reactivity.Signal(0);

                private int _seen;

                public System.Action? OnPick { get; set; }

                [Ignore]
                protected override void Render()
                {
                    _seen = _count.Value;

                    Box(box =>
                    {
                        OnPick = () => _count.Value++;
                        box.Text = $"{_seen}";
                    });
                }
            }
            """
        );

        await AssertCompilesAndEmits(
            run,
            """
            _seen = _count.Value;
            Box(box =>
            {
            OnPick = () => _count.Value++;
            box.Text = $"{_seen}";
            });
            """
        );
    }

    [Test]
    public async Task ConditionalAndPatternReadsAreDynamic()
    {
        var run = GeneratorHarness.Run(
            """
            public sealed partial class Reads : Component<Reads>
            {
                private readonly Signal<string>? _name = null;

                private readonly Signal<int> _mode = Reactivity.Signal(0);

                [Ignore]
                protected override void Render()
                {
                    Box((box) => box.Text = _name?.Value ?? "");

                    if (_mode is { Value: 1 })
                    {
                        Label("one");
                    }
                }
            }
            """
        );

        await AssertCompilesAndEmits(
            run,
            $$"""
            Box(box =>
            {
            {{View}}.Bind(() => box.Text = _name?.Value ?? "");
            });
            {{View}}.Show(() => _mode is { Value: 1 }, () =>
            """
        );
    }

    [Test]
    public async Task AParenthesizedReadIsDynamic()
    {
        var run = GeneratorHarness.Run(
            """
            public sealed partial class Wrapped : Component<Wrapped>
            {
                private readonly Signal<int> _count = Reactivity.Signal(0);

                [Ignore]
                protected override void Render() => Box(box => box.Text = (_count.Value > 0 ? "on" : "off"));
            }
            """
        );

        await AssertCompilesAndEmits(
            run,
            $"{View}.Bind(() => box.Text = (_count.Value > 0 ? \"on\" : \"off\"));"
        );
    }

    [Test]
    public async Task AStaticIfStaysAnIf()
    {
        var run = GeneratorHarness.Run(
            """
            public sealed partial class Flagged : Component<Flagged>
            {
                public bool Compact { get; set; }

                [Ignore]
                protected override void Render()
                {
                    if (Compact)
                    {
                        Label("compact");
                    }
                    else
                    {
                        Label("full");
                    }
                }
            }
            """
        );

        await AssertCompilesAndEmits(
            run,
            $$"""
            if (Compact)
            {
            Label(__node0 => {{View}}.Text("compact"));
            }
            else
            {
            Label(__node1 => {{View}}.Text("full"));
            }
            """
        );
    }

    [Test]
    public async Task ADynamicIfBecomesShowAndAnElseIfNests()
    {
        var run = GeneratorHarness.Run(
            """
            public sealed partial class Toggle : Component<Toggle>
            {
                private readonly Signal<bool> _open = Reactivity.Signal(false);

                private readonly Signal<bool> _busy = Reactivity.Signal(false);

                [Ignore]
                protected override void Render()
                {
                    if (_open.Value)
                    {
                        Label("open");
                    }

                    if (_busy.Value)
                        Label("busy");
                    else if (_open.Value)
                        Label("idle");
                    else
                        Label("closed");
                }
            }
            """
        );

        await AssertCompilesAndEmits(
            run,
            $$"""
            {{View}}.Show(() => _open.Value, () =>
            {
            Label(__node0 => {{View}}.Text("open"));
            });
            {{View}}.Show(() => _busy.Value, () =>
            {
            Label(__node1 => {{View}}.Text("busy"));
            },
            () =>
            {
            {{View}}.Show(() => _open.Value, () =>
            {
            Label(__node2 => {{View}}.Text("idle"));
            },
            () =>
            {
            Label(__node3 => {{View}}.Text("closed"));
            });
            });
            """
        );
    }

    [Test]
    public async Task AForeachBecomesForKeyedByTheItemOrByKeyedBy()
    {
        var run = GeneratorHarness.Run(
            """
            public sealed record Entry(int Id, string Name);

            public sealed partial class Names : Component<Names>
            {
                private readonly Signal<System.Collections.Generic.IReadOnlyList<Entry>> _entries =
                    Reactivity.Signal<System.Collections.Generic.IReadOnlyList<Entry>>([]);

                private readonly System.Collections.Generic.List<string> _fixed = ["a"];

                [Ignore]
                protected override void Render()
                {
                    foreach (var entry in _entries.Value)
                    {
                        Label(entry.Name);
                    }

                    foreach (var entry in _entries.Value.KeyedBy(entry => entry.Id))
                    {
                        Label(entry.Name);
                    }

                    foreach (var name in _fixed)
                    {
                        Label(name);

                        for (var index = 0; index < 2; index++)
                        {
                            if (index == 1)
                            {
                                break;
                            }
                        }
                    }
                }
            }
            """
        );

        await AssertCompilesAndEmits(
            run,
            $$"""
            {{View}}.For(() => _entries.Value, entry =>
            {
            Label(__node0 => {{View}}.Text(entry.Name));
            });
            {{View}}.For(() => _entries.Value, entry => entry.Id, entry =>
            {
            Label(__node1 => {{View}}.Text(entry.Name));
            });
            {{View}}.For(() => _fixed, name =>
            """
        );
    }

    [Test]
    public async Task AComponentCallSetsItsPropertiesAndGetsAThrowingStub()
    {
        var run = GeneratorHarness.Run(
            Card
                + """
                public sealed class Check : Component<Check>
                {
                    public bool Checked { get; set; }

                    public override void Build() { }
                }

                public sealed partial class Page : Component<Page>
                {
                    private readonly Signal<int> _count = Reactivity.Signal(0);

                    [Ignore]
                    protected override void Render()
                    {
                        Card(title: "Solo");
                        Card(title: $"#{_count.Value}", onClose: () => _count.Value = 0);
                        Card();
                        Check(@checked: true);
                    }
                }
                """
        );

        await AssertCompilesAndEmits(
            run,
            $$"""
            global::Card.Create(__node0 =>
            {
            __node0.Title = "Solo";
            });
            global::Card.Create(__node1 =>
            {
            __node1.Title = {{View}}.Live(() => $"#{_count.Value}");
            __node1.OnClose = () => _count.Value = 0;
            });
            global::Card.Create();
            global::Check.Create(__node2 =>
            {
            __node2.Checked = true;
            });
            """
        );

        await AssertCompilesAndEmits(
            run,
            """
            [global::Metano.Annotations.Ignore, global::Metanui.Ui.RenderOnly]
            private static void Card(string title = default!, global::System.Action? onClose = default!, global::System.Action? content = default!) => throw new global::Metanui.Ui.RenderOnlyException();
            """
        );

        await AssertCompilesAndEmits(run, "private static void Check(bool @checked = default!,");
    }

    [Test]
    public async Task AMemberNamedLikeAViewEntryPointDoesNotCaptureTheGeneratedCall()
    {
        var run = GeneratorHarness.Run(
            """
            public sealed partial class Shadowing : Component<Shadowing>
            {
                private readonly Signal<bool> _open = Reactivity.Signal(false);

                [Ignore]
                protected override void Render()
                {
                    if (_open.Value)
                    {
                        Label("open");
                    }
                }

                private void Show(string reason) { }

                private static void Text(string value) { }
            }
            """
        );

        await AssertCompilesAndEmits(run, $"{View}.Show(() => _open.Value, () =>");
    }

    [Test]
    public async Task UsingsInsideANamespaceStayInsideIt()
    {
        var run = GeneratorHarness.Run(
            """
            using Metano.Annotations;
            using Metanui.Ui;

            namespace App.Views
            {
                using static Elements;

                public sealed partial class Home : Component<Home>
                {
                    [Ignore]
                    protected override void Render() => Label("home");
                }
            }
            """,
            withUsings: false
        );

        await AssertCompilesAndEmits(
            run,
            $$"""
            using Metano.Annotations;
            using Metanui.Ui;
            namespace App.Views
            {
            using static Elements;
            partial class Home
            {
            public override void Build()
            {
            Label(__node0 => {{View}}.Text("home"));
            """
        );
    }

    [Test]
    public async Task ANestedOrGenericComponentKeepsItsTypeHeaders()
    {
        var run = GeneratorHarness.Run(
            """
            public static partial class Screens<TModel>
            {
                public sealed partial class Detail : Component<Detail>
                {
                    [Ignore]
                    protected override void Render() => Label("detail");
                }
            }

            public sealed partial class Pick<T> : Component<Pick<T>>
            {
                public T? Value { get; set; }

                [Ignore]
                protected override void Render() => Label($"{Value}");
            }
            """
        );

        await AssertCompilesAndEmits(
            run,
            "partial class Screens<TModel>\n{\npartial class Detail\n{"
        );

        await AssertCompilesAndEmits(run, "partial class Pick<T>\n{");
    }

    [Test]
    public async Task AnEscapedBuilderParameterStillBinds()
    {
        var run = GeneratorHarness.Run(
            """
            public sealed partial class Escaped : Component<Escaped>
            {
                private readonly Signal<int> _count = Reactivity.Signal(0);

                [Ignore]
                protected override void Render() => Box(@class => @class.Text = $"{_count.Value}");
            }
            """
        );

        await AssertCompilesAndEmits(
            run,
            $$"""
            Box(@class =>
            {
            {{View}}.Bind(() => @class.Text = $"{_count.Value}");
            """
        );
    }

    [Test]
    public async Task ARegionAroundRenderIsNotARenderDirective()
    {
        var run = GeneratorHarness.Run(
            """
            public sealed partial class Regioned : Component<Regioned>
            {
                #region Rendering

                [Ignore]
                protected override void Render() => Label("x");

                #endregion
            }
            """
        );

        await AssertCompilesAndEmits(run, "partial class Regioned");
    }

    [Test]
    public async Task CopiedCodeKeepsAMultiLineVerbatimString()
    {
        var run = GeneratorHarness.Run(
            """
            public sealed partial class Poem : Component<Poem>
            {
                [Ignore]
                protected override void Render()
                {
                    var text = @"first
            second";

                    Label(text);
                }
            }
            """
        );

        await Assert.That(run.CompileErrors).IsEmpty();
        await Assert.That(run.Generated).Contains("var text = @\"first\nsecond\";");
    }

    private static async Task AssertCompilesAndEmits(GeneratorRun run, string expected)
    {
        await Assert.That(run.DiagnosticIds).IsEmpty();
        await Assert.That(run.CompileErrors).IsEmpty();
        await Assert.That(run.GeneratedProblems).IsEmpty();
        await Assert.That(run.Code).Contains(GeneratorRun.Trimmed(expected));
    }
}
