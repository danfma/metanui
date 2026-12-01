using System.Linq;
using System.Threading;
using Metanui.Ui.Generators.Symbols;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Metanui.Ui.Generators.Reading;

/// <summary>
/// Decides whether an expression reads reactive state when evaluated: a read of <c>Value</c> on a
/// <c>Signal&lt;T&gt;</c>, <c>Computed&lt;T&gt;</c> or <c>Prop&lt;T&gt;</c> (plain, <c>?.Value</c>, or
/// a property pattern), outside any lambda (a lambda runs later, so its reads do not belong to this
/// expression).
/// </summary>
/// <remarks>
/// A method call that reads a signal inside is not seen. Solid treats every call as dynamic; this is
/// the precise end of that trade-off.
/// </remarks>
internal static class ReactiveReads
{
    public static bool Any(
        SemanticModel model,
        ExpressionSyntax expression,
        CancellationToken cancellation
    ) =>
        model.GetOperation(WithoutParentheses(expression), cancellation) is { } operation
        && ReadsReactiveValue(operation);

    /// <summary>C# has no operation for a parenthesized expression: <c>GetOperation</c> answers for its content.</summary>
    private static ExpressionSyntax WithoutParentheses(ExpressionSyntax expression) =>
        expression is ParenthesizedExpressionSyntax parenthesized
            ? WithoutParentheses(parenthesized.Expression)
            : expression;

    private static bool ReadsReactiveValue(IOperation operation) =>
        operation is not IAnonymousFunctionOperation
        && (IsReactiveValue(operation) || operation.ChildOperations.Any(ReadsReactiveValue));

    private static bool IsReactiveValue(IOperation operation) =>
        operation switch
        {
            IPropertyReferenceOperation reference => IsValueOfCell(reference.Property),
            IPropertySubpatternOperation { Member: IPropertyReferenceOperation member } =>
                IsValueOfCell(member.Property),
            _ => false,
        };

    private static bool IsValueOfCell(IPropertySymbol property) =>
        property.Name == "Value" && MetanuiSymbols.IsReactiveCell(property.ContainingType);
}
