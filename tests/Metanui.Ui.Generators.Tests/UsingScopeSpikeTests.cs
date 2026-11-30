namespace Metanui.Ui.Generators.Tests;

/// <summary>Spike: <c>using (Box(out var box)) { ... }</c> as an alternative element form in Render.</summary>
public sealed class UsingScopeSpikeTests
{
    private const string Fields = """
        private readonly Signal<int> _count = Reactivity.Signal(0);

        private readonly Signal<bool> _open = Reactivity.Signal(false);
        """;

    [Test]
    public async Task AUsingScopeEmitsTheSameBuildAsABuilderLambda()
    {
        var lambda = GeneratorHarness.Run(
            $$"""
            public sealed partial class Sample : Component<Sample>
            {
                {{Fields}}

                [Ignore]
                protected override void Render()
                {
                    Box(row =>
                    {
                        row.ClassName = "row";
                        Label($"{_count.Value}");

                        Box(inner =>
                        {
                            inner.Text = $"{_count.Value}";

                            if (_open.Value)
                            {
                                Label("open");
                            }
                        });
                    });
                }
            }
            """
        );
        var scoped = GeneratorHarness.Run(
            $$"""
            public sealed partial class Sample : Component<Sample>
            {
                {{Fields}}

                [Ignore]
                protected override void Render()
                {
                    using (Box(out var row))
                    {
                        row.ClassName = "row";
                        Label($"{_count.Value}");

                        using (Box(out var inner))
                        {
                            inner.Text = $"{_count.Value}";

                            if (_open.Value)
                            {
                                Label("open");
                            }
                        }
                    }
                }
            }
            """
        );

        await Assert.That(scoped.DiagnosticIds).IsEmpty();
        await Assert.That(scoped.CompileErrors).IsEmpty();
        await Assert.That(scoped.Code).IsEqualTo(lambda.Code);
    }

    [Test]
    public async Task AScopeWithoutAnElementGetsAFreshBuilderName()
    {
        var run = GeneratorHarness.Run(
            """
            public sealed partial class Sample : Component<Sample>
            {
                [Ignore]
                protected override void Render()
                {
                    using (Box())
                    {
                        Label("a");

                        using (Box())
                        {
                            Label("b");
                        }
                    }
                }
            }
            """
        );

        await Assert.That(run.DiagnosticIds).IsEmpty();
        await Assert.That(run.CompileErrors).IsEmpty();
        await Assert
            .That(run.Code)
            .Contains(
                "Box(__scope0 =>\n{\nLabel(__node0 => global::Metanui.Ui.View.Text(\"a\"));\nBox(__scope1 =>"
            );
    }

    [Test]
    public async Task AScopeOutsideRenderIsMui0007()
    {
        var diagnostics = await GeneratorHarness.Analyze(
            """
            public static class Elsewhere
            {
                public static void Build()
                {
                    using (Box(out var row)) { }
                }
            }
            """
        );

        await Assert
            .That(diagnostics.Select(diagnostic => diagnostic.Id))
            .IsEquivalentTo(["MUI0007"]);
    }
}
