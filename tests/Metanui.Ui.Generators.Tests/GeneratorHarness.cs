using System.Collections.Immutable;
using Metanui.Ui.Generators.Analysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Metanui.Ui.Generators.Tests;

/// <summary>Compiles inline sources against the Metanui runtime and runs the generator over them.</summary>
internal static class GeneratorHarness
{
    /// <summary>
    /// What every source gets: a fake platform (<c>Box</c> and <c>Label</c> elements with builder
    /// overloads and render-only text shortcuts), as <c>Html</c> provides on the web.
    /// </summary>
    public const string Platform = """
        using Metano.Annotations;
        using Metanui.Ui;

        public sealed class Element
        {
            public string Text { get; set; } = "";

            public string ClassName { get; set; } = "";
        }

        [RenderNodes]
        public static partial class Elements
        {
            public static void Box(System.Action<Element> build) { }

            public static void Label(System.Action<Element> build) { }

            [Ignore, RenderOnly]
            public static void Label(string text) => throw new RenderOnlyException();
        }

        public static class ElementEvents
        {
            public static void OnPick(this Element element, System.Action handler) { }
        }
        """;

    private const string Usings = """
        using Metano.Annotations;
        using Metanui.Reactive;
        using Metanui.Ui;
        using static Elements;
        using static Metanui.Ui.View;

        """;

    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    private static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path)),
    ];

    /// <summary>Parses a component source; <paramref name="withUsings" /> prepends the common usings.</summary>
    public static SyntaxTree Parse(string source, string path, bool withUsings = true) =>
        CSharpSyntaxTree.ParseText(withUsings ? Usings + source : source, ParseOptions, path);

    /// <summary>
    /// Compiles the sources over the platform, whose node surface (<c>[RenderNodes]</c>) is generated
    /// first, as it would be in the platform's own assembly.
    /// </summary>
    public static Compilation Compile(params SyntaxTree[] trees)
    {
        var compilation = CompileRaw(trees);

        CSharpGeneratorDriver
            .Create([new NodeSurfaceGenerator().AsSourceGenerator()], parseOptions: ParseOptions)
            .RunGeneratorsAndUpdateCompilation(compilation, out var withSurface, out _);

        return withSurface;
    }

    private static CSharpCompilation CompileRaw(params SyntaxTree[] trees) =>
        CSharpCompilation.Create(
            "Components",
            [CSharpSyntaxTree.ParseText(Platform, ParseOptions, "Platform.cs"), .. trees],
            References,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable
            )
        );

    public static GeneratorDriver CreateDriver() =>
        CSharpGeneratorDriver.Create(
            [new RenderGenerator().AsSourceGenerator()],
            parseOptions: ParseOptions,
            driverOptions: new GeneratorDriverOptions(
                IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true
            )
        );

    /// <summary>Runs the generator over one component source.</summary>
    public static GeneratorRun Run(string source, bool withUsings = true)
    {
        var compilation = Compile(Parse(source, "Component.cs", withUsings));
        var driver = CreateDriver()
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);

        return new GeneratorRun(driver.GetRunResult(), output);
    }

    /// <summary>The analyzer's diagnostics over the sources plus what the generator added.</summary>
    public static async Task<ImmutableArray<Diagnostic>> Analyze(string source)
    {
        var run = Run(source);
        var analyzed = run.Output.WithAnalyzers([new RenderOnlyCallAnalyzer()]);

        return await analyzed.GetAnalyzerDiagnosticsAsync();
    }
}

/// <summary>One generator run: what it produced and the compilation with its output added.</summary>
internal sealed record GeneratorRun(GeneratorDriverRunResult Result, Compilation Output)
{
    public string Generated =>
        string.Join("\n", Result.GeneratedTrees.Select(tree => tree.GetText().ToString()));

    public IEnumerable<string> DiagnosticIds =>
        Result.Diagnostics.Select(diagnostic => diagnostic.Id);

    /// <summary>Compiler errors of the sources plus the generated code: none means the output compiles.</summary>
    public IEnumerable<string> CompileErrors =>
        Output
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Select(diagnostic => diagnostic.ToString());

    /// <summary>
    /// Warnings and errors located in the generated code: under TreatWarningsAsErrors a warning there
    /// breaks the consumer's build.
    /// </summary>
    public IEnumerable<string> GeneratedProblems =>
        Output
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning)
            .Where(diagnostic =>
                diagnostic.Location.SourceTree is { } tree && Result.GeneratedTrees.Contains(tree)
            )
            .Select(diagnostic => diagnostic.ToString());

    /// <summary>The generated code with each line trimmed, for indentation-free assertions.</summary>
    public string Code => Trimmed(Generated);

    /// <summary>Trims each line of <paramref name="code" />, as <see cref="Code" /> is.</summary>
    public static string Trimmed(string code) =>
        string.Join(
            "\n",
            code.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0)
        );
}
