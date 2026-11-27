using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Metanui.Ui.Generators.Ir;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Metanui.Ui.Generators.Reading;

/// <summary>
/// The C# front-end: reads the body of a component's <c>Render</c> override into render nodes.
/// </summary>
/// <remarks>
/// Spike rules. An element is a call whose only argument is a one-parameter lambda (the builder
/// lambda). A text element is a call with one non-lambda argument whose method group also has an
/// <c>Action&lt;T&gt;</c> overload. A component call names a known component. A <c>foreach</c> or an
/// <c>if</c> that contains any of those builds nodes; other statements are copied as written.
/// </remarks>
internal sealed class RenderReader(
    SemanticModel model,
    ComponentCatalog components,
    List<Diagnostic> diagnostics
)
{
    public IReadOnlyList<RenderNode> ReadBody(BlockSyntax body) => ReadStatements(body.Statements);

    private List<RenderNode> ReadStatements(IEnumerable<StatementSyntax> statements)
    {
        var nodes = new List<RenderNode>();

        foreach (var statement in statements)
        {
            nodes.Add(ReadStatement(statement));
        }

        return nodes;
    }

    private RenderNode ReadStatement(StatementSyntax statement) =>
        statement switch
        {
            ExpressionStatementSyntax expression => ReadExpressionStatement(expression.Expression),
            ForEachStatementSyntax loop when BuildsNodes(loop) => ReadForEach(loop),
            IfStatementSyntax branch when BuildsNodes(branch) => ReadIf(branch),
            WhileStatementSyntax
            or DoStatementSyntax
            or SwitchStatementSyntax
            or ForStatementSyntax when BuildsNodes(statement) => Unsupported(statement),
            _ => Verbatim(statement),
        };

    private RenderNode ReadExpressionStatement(ExpressionSyntax expression) =>
        expression switch
        {
            InvocationExpressionSyntax call => ReadCall(call),
            AssignmentExpressionSyntax
            {
                RawKind: (int)SyntaxKind.SimpleAssignmentExpression
            } write => new AssignNode(write.Left.ToString(), ReadExpression(write.Right)),
            _ => new VerbatimNode(expression.NormalizeWhitespace() + ";"),
        };

    private RenderNode ReadCall(InvocationExpressionSyntax call)
    {
        var name = CalledName(call);
        var arguments = call.ArgumentList.Arguments;

        if (name is not null && components.Find(name) is { } component)
        {
            return ReadComponent(component, arguments);
        }

        if (arguments.Count == 1 && arguments[0].Expression is SimpleLambdaExpressionSyntax lambda)
        {
            return ReadElement(call, lambda);
        }

        if (name == "Text" && arguments.Count == 1)
        {
            return new TextNode(ReadExpression(arguments[0].Expression));
        }

        if (arguments.Count == 1 && HasBuilderOverload(call))
        {
            return new TextElementNode(
                call.Expression.ToString(),
                ShapeOf(call),
                ReadExpression(arguments[0].Expression)
            );
        }

        return new VerbatimNode(call.NormalizeWhitespace() + ";");
    }

    private ElementNode ReadElement(
        InvocationExpressionSyntax call,
        SimpleLambdaExpressionSyntax lambda
    )
    {
        var body = lambda.Body switch
        {
            BlockSyntax block => ReadStatements(block.Statements),
            ExpressionSyntax expression => [ReadExpressionStatement(expression)],
            _ => [],
        };

        return new ElementNode(
            call.Expression.ToString(),
            ShapeOf(call),
            lambda.Parameter.Identifier.Text,
            body
        );
    }

    private ComponentNode ReadComponent(
        ComponentShape component,
        SeparatedSyntaxList<ArgumentSyntax> arguments
    )
    {
        var bound = new List<ComponentArgument>();

        foreach (var argument in arguments)
        {
            var parameter = argument.NameColon?.Name.Identifier.Text;
            var property = parameter is null ? null : component.FindProperty(parameter);

            if (property is null)
            {
                diagnostics.Add(
                    Diagnostic.Create(
                        GeneratorDiagnostics.UnnamedComponentArgument,
                        argument.GetLocation(),
                        component.Name
                    )
                );

                continue;
            }

            bound.Add(
                new ComponentArgument(
                    property.Name,
                    property.IsProp,
                    ReadExpression(argument.Expression)
                )
            );
        }

        return new ComponentNode(component.FullName, bound);
    }

    private ForEachNode ReadForEach(ForEachStatementSyntax loop) =>
        new(loop.Identifier.Text, ReadExpression(loop.Expression), ReadEmbedded(loop.Statement));

    private IfNode ReadIf(IfStatementSyntax branch)
    {
        var otherwise = branch.Else?.Statement switch
        {
            null => null,
            IfStatementSyntax nested => [ReadStatement(nested)],
            var statement => ReadEmbedded(statement),
        };

        return new IfNode(
            ReadExpression(branch.Condition),
            ReadEmbedded(branch.Statement),
            otherwise
        );
    }

    private List<RenderNode> ReadEmbedded(StatementSyntax statement) =>
        statement is BlockSyntax block
            ? ReadStatements(block.Statements)
            : [ReadStatement(statement)];

    private RenderExpression ReadExpression(ExpressionSyntax expression) =>
        new(expression.ToString(), ReactiveReads.Any(model, expression));

    private bool BuildsNodes(StatementSyntax statement) =>
        statement
            .DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Any(call => IsNodeCall(call));

    private bool IsNodeCall(InvocationExpressionSyntax call)
    {
        var name = CalledName(call);
        var arguments = call.ArgumentList.Arguments;

        return (name is not null && components.Find(name) is not null)
            || name == "Text"
            || (arguments.Count == 1 && arguments[0].Expression is SimpleLambdaExpressionSyntax)
            || (arguments.Count == 1 && HasBuilderOverload(call));
    }

    private ElementShape? ShapeOf(InvocationExpressionSyntax call)
    {
        var builder = model
            .GetMemberGroup(call.Expression)
            .OfType<IMethodSymbol>()
            .FirstOrDefault(method =>
                method.Parameters.Length == 1
                && method.Parameters[0].Type is INamedTypeSymbol parameter
                && IsBuilder(parameter)
            );

        if (builder is null)
        {
            return null;
        }

        var element = ((INamedTypeSymbol)builder.Parameters[0].Type).TypeArguments[0];

        return new ElementShape(
            builder.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            element.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            builder.Name.ToLowerInvariant()
        );
    }

    private bool HasBuilderOverload(InvocationExpressionSyntax call) =>
        model
            .GetMemberGroup(call.Expression)
            .OfType<IMethodSymbol>()
            .Any(method =>
                method.Parameters.Length == 1
                && method.Parameters[0].Type is INamedTypeSymbol parameter
                && IsBuilder(parameter)
            );

    private static bool IsBuilder(INamedTypeSymbol type) =>
        type is { Name: "Action", Arity: 1, ContainingNamespace.Name: "System" };

    private static string? CalledName(InvocationExpressionSyntax call) =>
        call.Expression switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.Text,
            MemberAccessExpressionSyntax member => member.Name.Identifier.Text,
            _ => null,
        };

    private RenderNode Unsupported(StatementSyntax statement)
    {
        diagnostics.Add(
            Diagnostic.Create(
                GeneratorDiagnostics.UnsupportedStatement,
                statement.GetLocation(),
                statement.Kind().ToString()
            )
        );

        return Verbatim(statement);
    }

    private static VerbatimNode Verbatim(StatementSyntax statement) =>
        new(statement.NormalizeWhitespace().ToFullString());
}
