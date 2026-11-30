using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Metanui.Ui.Generators.Reading;

/// <summary>
/// Finds the jumps that leave a statement body: <c>return</c>, <c>goto</c> and <c>yield</c> anywhere
/// in it, and <c>break</c>/<c>continue</c> that are not caught by a loop or <c>switch</c> inside it.
/// Nested lambdas and local functions are their own bodies, so their jumps stay inside.
/// </summary>
internal static class LiftedBodyJumps
{
    public static IEnumerable<StatementSyntax> Leaving(StatementSyntax body) =>
        body.DescendantNodesAndSelf(descendIntoChildren: node => node == body || !IsOwnBody(node))
            .OfType<StatementSyntax>()
            .Where(statement => LeavesBody(statement, body));

    private static bool LeavesBody(StatementSyntax statement, StatementSyntax body) =>
        statement switch
        {
            ReturnStatementSyntax or GotoStatementSyntax or YieldStatementSyntax => true,
            BreakStatementSyntax => !HasEnclosing(statement, body, IsBreakTarget),
            ContinueStatementSyntax => !HasEnclosing(statement, body, IsLoop),
            _ => false,
        };

    private static bool HasEnclosing(
        SyntaxNode node,
        StatementSyntax body,
        System.Func<SyntaxNode, bool> target
    ) => node.Ancestors().TakeWhile(ancestor => ancestor != body.Parent).Any(target);

    private static bool IsOwnBody(SyntaxNode node) =>
        node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax;

    private static bool IsLoop(SyntaxNode node) =>
        node
            is ForStatementSyntax
                or CommonForEachStatementSyntax
                or WhileStatementSyntax
                or DoStatementSyntax;

    private static bool IsBreakTarget(SyntaxNode node) =>
        IsLoop(node) || node is SwitchStatementSyntax;
}
