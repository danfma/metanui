using Metanui.Ui.Generators.Equality;
using Metanui.Ui.Generators.Surface;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Metanui.Ui.Generators.Pipeline;

/// <summary>Turns a <c>[RenderNodes]</c> class declaration into the <see cref="GeneratedUnit" /> of its node surface.</summary>
internal static class SurfaceUnitReader
{
    public static GeneratedUnit Read(GeneratorAttributeSyntaxContext context)
    {
        var factoryClass = (INamedTypeSymbol)context.TargetSymbol;
        var declaration = (ClassDeclarationSyntax)context.TargetNode;
        var hintName = factoryClass.ToDisplayString() + ".Nodes.g.cs";

        if (!CanHoldFactories(declaration, factoryClass))
        {
            return Failed(hintName, declaration.Identifier, factoryClass.Name);
        }

        var (surface, diagnostics) = NodeSurfaceReader.Read(factoryClass, declaration.Identifier);

        return new GeneratedUnit(hintName, NodeSurfaceWriter.Write(surface), new([.. diagnostics]));
    }

    /// <summary>The generated factories go in a top-level, non-generic <c>partial</c> part of the class.</summary>
    private static bool CanHoldFactories(
        ClassDeclarationSyntax declaration,
        INamedTypeSymbol factoryClass
    ) =>
        declaration.Modifiers.Any(SyntaxKind.PartialKeyword)
        && factoryClass.ContainingType is null
        && !factoryClass.IsGenericType;

    private static GeneratedUnit Failed(string hintName, SyntaxToken at, string name) =>
        new(
            hintName,
            null,
            new([EquatableDiagnostic.Create(GeneratorDiagnostics.NodesNotPartial, at, name)])
        );
}
