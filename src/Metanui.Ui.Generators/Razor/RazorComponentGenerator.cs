using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using Metanui.Ui.Generators.Emitting;
using Metanui.Ui.Generators.Reading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Metanui.Ui.Generators.Razor;

/// <summary>
/// Spike: generates a whole Metanui component from each <c>.razor</c> file (an <c>AdditionalFiles</c>
/// item): the class with its <c>@code</c> members, and its <c>Build</c>. The markup is translated into a
/// <c>Render</c> that the existing reader analyses in an in-memory compilation, so bindings follow the
/// same rule as a C# <c>Render</c>. The editor keeps seeing the file as a Blazor component; the build
/// drops Blazor's generator.
/// </summary>
/// <remarks>Spike: the whole set of <c>.razor</c> files is processed on every change (not incremental).</remarks>
[Generator(LanguageNames.CSharp)]
public sealed class RazorComponentGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor Unsupported = new(
        "MUI0101",
        "Razor not supported by Metanui",
        "{0}",
        "Metanui.Razor",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var files = context
            .AdditionalTextsProvider.Where(static file => file.Path.EndsWith(".razor"))
            .Select(static (file, cancellation) => (file.Path, Text: file.GetText(cancellation)?.ToString() ?? ""))
            .Collect();

        var project = context.AnalyzerConfigOptionsProvider.Select(static (options, _) => ProjectInfo(options.GlobalOptions));

        context.RegisterSourceOutput(
            files.Combine(context.CompilationProvider).Combine(project),
            static (output, input) => Generate(output, input.Left.Left, input.Left.Right, input.Right)
        );
    }

    private static (string RootNamespace, string ProjectDir) ProjectInfo(AnalyzerConfigOptions options)
    {
        options.TryGetValue("build_property.RootNamespace", out var root);
        options.TryGetValue("build_property.ProjectDir", out var directory);

        return (root ?? "", directory ?? "");
    }

    private static void Generate(
        SourceProductionContext output,
        ImmutableArray<(string Path, string Text)> files,
        Compilation compilation,
        (string RootNamespace, string ProjectDir) project
    )
    {
        if (files.IsEmpty)
        {
            return;
        }

        var parseOptions = (CSharpParseOptions?)compilation.SyntaxTrees.FirstOrDefault()?.Options ?? CSharpParseOptions.Default;
        var components = files.Select(file => Component.From(file.Path, file.Text, project)).ToList();

        // Pass 1: the classes alone, so a component tag can look up another component's parameters.
        var classTrees = components
            .Select(component =>
                CSharpSyntaxTree.ParseText(component.ClassSource(render: null), parseOptions, component.Path + ".class.cs")
            )
            .ToList();

        var withClasses = compilation.AddSyntaxTrees(classTrees);

        for (var index = 0; index < components.Count; index++)
        {
            GenerateOne(output, components[index], withClasses, classTrees[index], parseOptions);
        }
    }

    private static void GenerateOne(
        SourceProductionContext output,
        Component component,
        Compilation withClasses,
        SyntaxTree classTree,
        CSharpParseOptions parseOptions
    )
    {
        var problems = new List<string>(component.Document.Unsupported);
        var render = new RazorTranslator(withClasses, problems).Render(component.Document.Body);

        // Pass 2: this class with its Render, in place of its pass-1 tree, read by the C# front-end.
        var analysed = CSharpSyntaxTree.ParseText(component.ClassSource(render), parseOptions, component.Path + ".render.cs");
        var compilation = withClasses.ReplaceSyntaxTree(classTree, analysed);
        var model = compilation.GetSemanticModel(analysed);
        var declaration = analysed.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>().First();
        var renderMethod = declaration.Members.OfType<MethodDeclarationSyntax>().First(method => method.Identifier.Text == "Render");

        if (model.GetDeclaredSymbol(declaration) is not { } type)
        {
            return;
        }

        var reader = new RenderReader(model, type, output.CancellationToken);
        var nodes = reader.Read(renderMethod);

        problems.AddRange(reader.Diagnostics.Select(diagnostic => diagnostic.ToDiagnostic().GetMessage()));

        foreach (var problem in problems)
        {
            output.ReportDiagnostic(
                Diagnostic.Create(Unsupported, Location.Create(component.Path, default, default), $"{Path.GetFileName(component.Path)}: {problem}")
            );
        }

        var build = PartialWriter.Write(PartialShapeReader.Read(declaration, []), nodes);

        output.AddSource($"{component.Namespace}.{component.Name}.razor.g.cs", SourceText.From(component.ClassSource(render: null), Encoding.UTF8));
        output.AddSource($"{component.Namespace}.{component.Name}.razor.Build.g.cs", SourceText.From(build, Encoding.UTF8));
    }

    /// <summary>A <c>.razor</c> file: its path, parsed document, class name and namespace.</summary>
    private sealed class Component(string path, RazorDocument document, string name, string ns)
    {
        public string Path { get; } = path;

        public RazorDocument Document { get; } = document;

        public string Name { get; } = name;

        public string Namespace { get; } = ns;

        public string ClassSource(string? render) => RazorTranslator.ClassSource(Document, Namespace, Name, render);

        /// <summary>The class is named after the file; the namespace is <c>@namespace</c>, or the root namespace plus the folders.</summary>
        public static Component From(string path, string text, (string RootNamespace, string ProjectDir) project)
        {
            var document = RazorParser.Parse(text);
            var name = System.IO.Path.GetFileNameWithoutExtension(path);

            return new Component(path, document, name, document.Namespace ?? FolderNamespace(path, project));
        }

        private static string FolderNamespace(string path, (string RootNamespace, string ProjectDir) project)
        {
            var directory = System.IO.Path.GetDirectoryName(path) ?? "";
            var relative = directory.StartsWith(project.ProjectDir) ? directory.Substring(project.ProjectDir.Length) : "";
            var folders = relative.Split(['/', '\\'], System.StringSplitOptions.RemoveEmptyEntries);

            return string.Join(".", new[] { project.RootNamespace }.Concat(folders).Where(part => part.Length > 0));
        }
    }
}
