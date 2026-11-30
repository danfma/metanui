namespace Metanui.Ui.Generators.Tests;

/// <summary>Spike (fluent nodes): node chains and <c>using</c> scopes as element forms in Render.</summary>
public sealed class UsingScopeSpikeTests
{
    private const string Fields = """
        private readonly Signal<int> _count = Reactivity.Signal(0);

        private readonly Signal<string> _name = Reactivity.Signal("x");

        private readonly Signal<bool> _open = Reactivity.Signal(false);
        """;

    [Test]
    public async Task AFluentNodeEmitsTheSameBuildAsABuilderLambda()
    {
        var lambda = Run(
            """
            Box(row =>
            {
                row.ClassName = "row";
                row.Text = $"{_count.Value}";
                row.OnPick(Pick);
                Label($"{_count.Value}");

                Box(inner =>
                {
                    inner.Text = _name.Value;

                    if (_open.Value)
                    {
                        Label("open");
                    }
                });
            });
            """
        );
        var fluent = Run(
            """
            using (var row = Box().ClassName("row").Text($"{_count.Value}").OnPick(Pick))
            {
                Label($"{_count.Value}");

                using (var inner = Box().Text(_name))
                {
                    if (_open.Value)
                    {
                        Label("open");
                    }
                }
            }
            """
        );

        await Assert.That(fluent.DiagnosticIds).IsEmpty();
        await Assert.That(fluent.CompileErrors).IsEmpty();
        await Assert.That(fluent.Code).IsEqualTo(lambda.Code);
    }

    [Test]
    public async Task ALeafNodeIsOneStatementAndAReaderIsDynamic()
    {
        var run = Run(
            """
            Box().ClassName("leaf").Text(() => $"{_count.Value}");
            using (Box()) { Label("child"); }
            """
        );

        await Assert.That(run.DiagnosticIds).IsEmpty();
        await Assert.That(run.CompileErrors).IsEmpty();
        await Assert
            .That(run.Code)
            .Contains(
                "Box(__scope0 =>\n{\n__scope0.ClassName = \"leaf\";\nglobal::Metanui.Ui.View.Bind(() => __scope0.Text = $\"{_count.Value}\");\n});\nBox(__scope1 =>\n{\nLabel("
            );
    }

    [Test]
    public async Task ANodeFactoryOutsideRenderIsMui0007()
    {
        var diagnostics = await GeneratorHarness.Analyze(
            """
            public static class Elsewhere
            {
                public static void Build() => Box().ClassName("x");
            }
            """
        );

        await Assert
            .That(diagnostics.Select(diagnostic => diagnostic.Id))
            .IsEquivalentTo(["MUI0007"]);
    }

    private static GeneratorRun Run(string render) =>
        GeneratorHarness.Run(
            $$"""
            public sealed partial class Sample : Component<Sample>
            {
                {{Fields}}

                [Ignore]
                protected override void Render()
                {
                    {{render}}
                }

                private void Pick() { }
            }
            """
        );
}
