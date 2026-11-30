using System.Linq;
using System.Threading;
using Metanui.Ui.Generators.Emitting;
using Metanui.Ui.Generators.Equality;
using Metanui.Ui.Generators.Reading;
using Metanui.Ui.Generators.Symbols;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Metanui.Ui.Generators.Pipeline;

/// <summary>
/// The generator's composition: checks that a class overriding <c>Render</c> can get a
/// <c>Build</c>, reads its <c>Render</c> (front-end), and writes its partial (back-end).
/// </summary>
internal static class RenderUnitReader
{
    /// <summary>The syntax-only filter: a class declaring <c>override ... Render()</c>.</summary>
    public static bool MayRender(SyntaxNode node) =>
        node is ClassDeclarationSyntax declaration && RenderOverride(declaration) is not null;

    public static GeneratedUnit? Read(
        ClassDeclarationSyntax declaration,
        SemanticModel model,
        CancellationToken cancellation
    )
    {
        var render = RenderOverride(declaration)!;

        if (render is { Body: null, ExpressionBody: null })
        {
            return null;
        }

        if (
            model.GetDeclaredSymbol(declaration, cancellation) is not { } type
            || !MetanuiSymbols.IsComponent(type)
        )
        {
            return null;
        }

        return Check(declaration, render, model, type, cancellation)
            ?? Generate(declaration, render, model, type, cancellation);
    }

    /// <summary>A unit holding only the diagnostic, when the component cannot get a <c>Build</c>.</summary>
    private static GeneratedUnit? Check(
        ClassDeclarationSyntax declaration,
        MethodDeclarationSyntax render,
        SemanticModel model,
        INamedTypeSymbol type,
        CancellationToken cancellation
    )
    {
        if (PartialShapeReader.FirstNonPartial(declaration) is { } notPartial)
        {
            return Failed(
                type,
                GeneratorDiagnostics.NotPartial,
                notPartial.Identifier,
                notPartial.Identifier.ValueText
            );
        }

        if (
            model.GetDeclaredSymbol(render, cancellation) is not { } method
            || !MetanuiSymbols.IsIgnored(method)
        )
        {
            return Failed(
                type,
                GeneratorDiagnostics.RenderNotIgnored,
                render.Identifier,
                type.Name
            );
        }

        return null;
    }

    private static GeneratedUnit Generate(
        ClassDeclarationSyntax declaration,
        MethodDeclarationSyntax render,
        SemanticModel model,
        INamedTypeSymbol type,
        CancellationToken cancellation
    )
    {
        var reader = new RenderReader(model, type, cancellation);
        var nodes = reader.Read(render);
        var shape = PartialShapeReader.Read(declaration, reader.CalledComponents);

        return new GeneratedUnit(
            HintName(type),
            PartialWriter.Write(shape, nodes),
            new([.. reader.Diagnostics])
        );
    }

    private static MethodDeclarationSyntax? RenderOverride(ClassDeclarationSyntax declaration) =>
        declaration.Members.OfType<MethodDeclarationSyntax>().FirstOrDefault(IsRenderOverride);

    private static bool IsRenderOverride(MethodDeclarationSyntax method) =>
        method.Identifier.ValueText == RuntimeNames.RenderMethod
        && method.ParameterList.Parameters.Count == 0
        && method.Modifiers.Any(SyntaxKind.OverrideKeyword);

    private static GeneratedUnit Failed(
        INamedTypeSymbol type,
        DiagnosticDescriptor descriptor,
        SyntaxToken at,
        string argument
    ) => new(HintName(type), null, new([EquatableDiagnostic.Create(descriptor, at, argument)]));

    private static string HintName(INamedTypeSymbol type) =>
        type.ToDisplayString().Replace('<', '_').Replace('>', '_').Replace(", ", "_")
        + ".Build.g.cs";
}
