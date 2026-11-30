using Microsoft.CodeAnalysis;

namespace Metanui.Ui.Generators.Tests;

/// <summary>Which edits re-emit a component's partial.</summary>
public sealed class IncrementalityTests
{
    private const string Card = """
        public sealed class Card : Component<Card>
        {
            public string Title { get; set; } = "";

            public override void Build() { }
        }
        """;

    private const string Page = """
        public sealed partial class Page : Component<Page>
        {
            [Ignore]
            protected override void Render() => Card(title: "x");
        }
        """;

    [Test]
    public async Task AnUnrelatedEditEmitsNothingNew()
    {
        var notes = GeneratorHarness.Parse("public static class Notes { }", "Notes.cs");
        var (compilation, driver) = FirstRun(Parse(Card, "Card.cs"), Parse(Page, "Page.cs"), notes);

        var edited = compilation.ReplaceSyntaxTree(
            notes,
            GeneratorHarness.Parse(
                "public static class Notes { public const int Count = 1; }",
                "Notes.cs"
            )
        );

        var reasons = driver
            .RunGenerators(edited)
            .GetRunResult()
            .Results.Single()
            .TrackedSteps[RenderGenerator.RenderUnitsStep]
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason)
            .ToList();

        await Assert.That(reasons).IsNotEmpty();
        await Assert.That(reasons).DoesNotContain(IncrementalStepRunReason.Modified);
        await Assert.That(reasons).DoesNotContain(IncrementalStepRunReason.New);
    }

    [Test]
    public async Task AnEditToACalledComponentUpdatesTheCallersStub()
    {
        var card = Parse(Card, "Card.cs");
        var (compilation, driver) = FirstRun(card, Parse(Page, "Page.cs"));

        var edited = compilation.ReplaceSyntaxTree(
            card,
            GeneratorHarness.Parse(
                Card.Replace(
                    "public string Title",
                    "public int Size { get; set; }\n\n    public string Title"
                ),
                "Card.cs"
            )
        );

        var generated = driver
            .RunGenerators(edited)
            .GetRunResult()
            .GeneratedTrees.Single()
            .ToString();

        await Assert
            .That(generated)
            .Contains("private static void Card(int size = default!, string title = default!");
    }

    private static SyntaxTree Parse(string source, string path) =>
        GeneratorHarness.Parse(source, path);

    private static (Compilation Compilation, GeneratorDriver Driver) FirstRun(
        params SyntaxTree[] trees
    )
    {
        var compilation = GeneratorHarness.Compile(trees);

        return (compilation, GeneratorHarness.CreateDriver().RunGenerators(compilation));
    }
}
