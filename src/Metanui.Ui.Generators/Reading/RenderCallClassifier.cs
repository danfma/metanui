using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Metanui.Ui.Generators.Symbols;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Metanui.Ui.Generators.Reading;

/// <summary>
/// Classifies the calls of one <c>Render</c> against the semantic model, once per call.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>element: a call to a static <c>void</c> method taking one <c>Action&lt;T&gt;</c>, given one
/// one-parameter lambda (the builder lambda);</item>
/// <item>text element: a call to a <c>[RenderOnly]</c> method with a sibling builder overload, given
/// one non-lambda argument;</item>
/// <item>text: <c>View.Text(...)</c>;</item>
/// <item>component: a simple name that names a component type.</item>
/// </list>
/// </remarks>
internal sealed class RenderCallClassifier(SemanticModel model, CancellationToken cancellation)
{
    private readonly Dictionary<InvocationExpressionSyntax, RenderCall> _calls = [];

    private readonly Dictionary<string, ComponentShape?> _componentsByName = [];

    /// <summary>The components found so far, by name.</summary>
    public IEnumerable<ComponentShape> Components =>
        _componentsByName.Values.OfType<ComponentShape>();

    public RenderCall Classify(InvocationExpressionSyntax call)
    {
        if (!_calls.TryGetValue(call, out var classified))
        {
            classified = ClassifyOnce(call);
            _calls[call] = classified;
        }

        return classified;
    }

    /// <summary>Whether any call inside <paramref name="node" /> creates nodes.</summary>
    public bool BuildsNodes(SyntaxNode node) =>
        node.DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Any(call => Classify(call).BuildsNodes);

    private RenderCall ClassifyOnce(InvocationExpressionSyntax call)
    {
        cancellation.ThrowIfCancellationRequested();

        if (FindComponent(call) is { } component)
        {
            return RenderCall.ForComponent(component);
        }

        if (ElementBuilder(call) is { } builder)
        {
            return RenderCall.ForElement(builder);
        }

        return BoundMethod(call) is { } method ? ClassifyBound(call, method) : RenderCall.Other;
    }

    /// <summary>The builder lambda of an element call, or null when the call is not one.</summary>
    private LambdaExpressionSyntax? ElementBuilder(InvocationExpressionSyntax call)
    {
        if (SingleArgument(call) is not LambdaExpressionSyntax lambda || !IsBuilderLambda(lambda))
        {
            return null;
        }

        return CandidateMethods(call).Any(IsElementFactory) ? lambda : null;
    }

    private static RenderCall ClassifyBound(InvocationExpressionSyntax call, IMethodSymbol method)
    {
        if (MetanuiSymbols.ReadNodeModifier(method) is not null)
        {
            return RenderCall.Of(RenderCallKind.Modifier);
        }

        if (IsNodeFactory(method))
        {
            return RenderCall.Of(RenderCallKind.NodeFactory);
        }

        if (IsTextShortcut(call, method))
        {
            return RenderCall.Of(RenderCallKind.TextElement);
        }

        if (IsViewText(call, method))
        {
            return RenderCall.Of(RenderCallKind.Text);
        }

        if (!MetanuiSymbols.IsRenderOnly(method))
        {
            return RenderCall.Other;
        }

        return RenderCall.Of(
            method.Name == RuntimeNames.KeyedByMethod
                ? RenderCallKind.KeyedBy
                : RenderCallKind.OtherRenderOnly
        );
    }

    /// <summary>A render-only factory taking nothing and returning a node, next to its builder overload (<c>Box()</c>).</summary>
    private static bool IsNodeFactory(IMethodSymbol method) =>
        method is { ReturnsVoid: false, Parameters.Length: 0 }
        && MetanuiSymbols.IsRenderOnly(method)
        && HasBuilderOverload(method);

    private ComponentShape? FindComponent(InvocationExpressionSyntax call)
    {
        if (call.Expression is not IdentifierNameSyntax identifier)
        {
            return null;
        }

        var name = identifier.Identifier.ValueText;

        if (!_componentsByName.TryGetValue(name, out var component))
        {
            component = ComponentShape.Find(model, call.SpanStart, name);
            _componentsByName[name] = component;
        }

        return component;
    }

    private static ExpressionSyntax? SingleArgument(InvocationExpressionSyntax call) =>
        call.ArgumentList.Arguments.Count == 1 ? call.ArgumentList.Arguments[0].Expression : null;

    private static bool IsBuilderLambda(LambdaExpressionSyntax lambda) =>
        lambda switch
        {
            SimpleLambdaExpressionSyntax => true,
            ParenthesizedLambdaExpressionSyntax parenthesized => parenthesized
                .ParameterList
                .Parameters
                .Count == 1,
            _ => false,
        };

    private static bool IsElementFactory(IMethodSymbol method) =>
        method is { IsStatic: true, ReturnsVoid: true, Parameters.Length: 1 }
        && MetanuiSymbols.IsBuilder(method.Parameters[0].Type);

    private static bool IsTextShortcut(InvocationExpressionSyntax call, IMethodSymbol method) =>
        SingleArgument(call) is not (null or LambdaExpressionSyntax)
        && MetanuiSymbols.IsRenderOnly(method)
        && HasBuilderOverload(method);

    private static bool IsViewText(InvocationExpressionSyntax call, IMethodSymbol method) =>
        SingleArgument(call) is not null
        && method is { Name: "Text", ContainingType: { Name: "View" } view }
        && MetanuiSymbols.IsInUi(view);

    /// <summary>A text shortcut rewrites into its sibling builder overload (<c>Label(Action&lt;T&gt;)</c>).</summary>
    private static bool HasBuilderOverload(IMethodSymbol method) =>
        method.ContainingType.GetMembers(method.Name).OfType<IMethodSymbol>().Any(IsElementFactory);

    private IMethodSymbol? BoundMethod(InvocationExpressionSyntax call) =>
        model.GetSymbolInfo(call.Expression, cancellation).Symbol as IMethodSymbol;

    /// <summary>
    /// The method a call binds to, or its candidates when it does not bind: during generation a
    /// builder lambda may hold a component call, which has no stub yet, so the call around it can fail.
    /// </summary>
    private IEnumerable<IMethodSymbol> CandidateMethods(InvocationExpressionSyntax call)
    {
        var info = model.GetSymbolInfo(call.Expression, cancellation);

        return info.Symbol is IMethodSymbol method
            ? [method]
            : info.CandidateSymbols.OfType<IMethodSymbol>();
    }
}
