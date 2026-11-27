using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Metanui.Ui.Generators.Reading;

/// <summary>
/// Decides whether an expression reads reactive state when evaluated: a read of <c>Value</c> on a
/// <c>Signal&lt;T&gt;</c>, <c>Computed&lt;T&gt;</c> or <c>Prop&lt;T&gt;</c>, outside any lambda (a lambda
/// runs later, so its reads do not belong to this expression).
/// </summary>
/// <remarks>Spike rule: a method call that reads a signal inside is not seen. Solid treats every call
/// as dynamic; this is the precise end of that trade-off.</remarks>
internal static class ReactiveReads
{
    public static bool Any(SemanticModel model, ExpressionSyntax expression) =>
        expression
            .DescendantNodesAndSelf(node => node is not AnonymousFunctionExpressionSyntax)
            .OfType<MemberAccessExpressionSyntax>()
            .Any(access => IsReactiveValue(model, access));

    private static bool IsReactiveValue(SemanticModel model, MemberAccessExpressionSyntax access) =>
        access.Name.Identifier.Text == "Value"
        && model.GetSymbolInfo(access).Symbol is IPropertySymbol property
        && property.ContainingType.OriginalDefinition is { Arity: 1 } owner
        && owner.Name is "Signal" or "Computed" or "Prop"
        && owner.ContainingNamespace.ToDisplayString() is "Metanui.Reactive" or "Metanui.Ui";
}
