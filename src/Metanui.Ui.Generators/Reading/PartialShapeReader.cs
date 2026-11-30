using System.Collections.Generic;
using System.Linq;
using Metanui.Ui.Generators.Ir;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Metanui.Ui.Generators.Reading;

/// <summary>Reads where a component is declared into the <see cref="PartialShape" /> of its generated partial.</summary>
internal static class PartialShapeReader
{
    public static PartialShape Read(
        ClassDeclarationSyntax declaration,
        IEnumerable<ComponentShape> calledComponents
    ) =>
        new(
            FileUsings(declaration),
            [.. Namespaces(declaration)],
            [.. ContainingTypes(declaration).Select(Header)],
            Header(declaration),
            [.. calledComponents.Select(component => component.ToStub())]
        );

    /// <summary>The first type in the declaration's nesting (itself included) that is not <c>partial</c>.</summary>
    public static TypeDeclarationSyntax? FirstNonPartial(ClassDeclarationSyntax declaration) =>
        ContainingTypes(declaration)
            .Append(declaration)
            .FirstOrDefault(type => !type.Modifiers.Any(SyntaxKind.PartialKeyword));

    /// <summary>The file's usings, minus <c>global using</c>s, which already apply to every file.</summary>
    private static List<string> FileUsings(SyntaxNode declaration) =>
        Usings(declaration.SyntaxTree.GetCompilationUnitRoot().Usings);

    private static IEnumerable<NamespaceScope> Namespaces(SyntaxNode declaration) =>
        declaration
            .Ancestors()
            .OfType<BaseNamespaceDeclarationSyntax>()
            .Reverse()
            .Select(scope => new NamespaceScope(scope.Name.ToString(), Usings(scope.Usings)));

    private static List<string> Usings(SyntaxList<UsingDirectiveSyntax> usings) =>
        [
            .. usings
                .Where(directive => directive.GlobalKeyword == default)
                .Select(directive => directive.ToString()),
        ];

    private static IEnumerable<TypeDeclarationSyntax> ContainingTypes(SyntaxNode declaration) =>
        declaration.Ancestors().OfType<TypeDeclarationSyntax>().Reverse();

    /// <summary>The partial header of a type: <c>partial record struct Outer&lt;T&gt;</c>.</summary>
    private static string Header(TypeDeclarationSyntax type)
    {
        var kind =
            type is RecordDeclarationSyntax record && record.ClassOrStructKeyword != default
                ? $"record {record.ClassOrStructKeyword.Text}"
                : type.Keyword.Text;

        return $"partial {kind} {type.Identifier.Text}{type.TypeParameterList}";
    }
}
