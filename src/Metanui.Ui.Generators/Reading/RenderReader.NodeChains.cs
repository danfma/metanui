using System.Collections.Generic;
using System.Linq;
using Metanui.Ui.Generators.Ir;
using Metanui.Ui.Generators.Symbols;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Metanui.Ui.Generators.Reading;

/// <summary>
/// The fluent node forms (0003): a chain <c>Box().A(a).B(b)</c> is the element
/// <c>Box(box =&gt; { box.A = a; ...; })</c>; <c>using (var box = chain) { ... }</c> and
/// <c>using (chain) { ... }</c> add children; <c>box.A(a);</c> inside the block configures it further.
/// </summary>
/// <remarks>
/// A partial part of <see cref="RenderReader" />: chains share its reading state (read calls, the
/// elements in scope, children read as statements). If chain reading grows, extract it into a
/// collaborator that calls back for children.
/// </remarks>
internal sealed partial class RenderReader
{
    /// <summary>The node scopes open around the statement being read, innermost last.</summary>
    private readonly List<NodeScope> _scopes = [];

    /// <summary>Every scope variable declared in this <c>Render</c>, checked for escapes at the end (MUI0017).</summary>
    private readonly List<(ILocalSymbol Local, UsingStatementSyntax Scope)> _scopeVariables = [];

    /// <summary>
    /// Counters for the names the generator introduces in <c>Build</c>: an unnamed scope's element
    /// (<c>__scope0</c>) and a modifier value evaluated once (<c>__value0</c>). The double underscore
    /// keeps them clear of user names; each is unique within one <c>Build</c>.
    /// </summary>
    private int _nextScope;

    private int _nextValue;

    /// <summary>A leaf chain (<c>Button().OnClick(Add);</c>) or modifiers on a scope variable (<c>row.Hidden(h);</c>).</summary>
    private RenderNode? ReadNodeChainStatement(ExpressionSyntax expression)
    {
        if (NodeChainOf(expression) is not { } chain)
        {
            return null;
        }

        if (chain.Factory is { } factory)
        {
            return ReadNodeElement(factory, chain.Modifiers, name: null, children: null);
        }

        var element = chain.Scope!.Emitted;

        return new SequenceNode([
            .. chain.Modifiers.Select(modifier => ReadModifier(element, modifier)),
        ]);
    }

    /// <summary><c>using (var box = chain) { ... }</c> or <c>using (chain) { ... }</c>, when the chain starts at a node factory.</summary>
    private ElementNode? ReadNodeScope(UsingStatementSyntax scope)
    {
        var declarator =
            scope.Declaration?.Variables.Count == 1 ? scope.Declaration.Variables[0] : null;

        var expression = declarator?.Initializer?.Value ?? scope.Expression;

        var chain = expression is null ? null : NodeChainOf(expression);

        if (chain?.Factory is not { } factory)
        {
            return null;
        }

        if (
            declarator is not null
            && model.GetDeclaredSymbol(declarator, cancellation) is ILocalSymbol local
        )
        {
            _scopeVariables.Add((local, scope));
        }

        return ReadNodeElement(factory, chain.Modifiers, declarator?.Identifier, scope.Statement);
    }

    /// <summary>A node element: the factory's builder form, with the modifiers in order, then the children.</summary>
    private ElementNode ReadNodeElement(
        InvocationExpressionSyntax factory,
        IReadOnlyList<InvocationExpressionSyntax> modifiers,
        SyntaxToken? name,
        StatementSyntax? children
    )
    {
        _readCalls.Add(factory);

        var emitted = name?.Text ?? $"__scope{_nextScope++}";

        var body = new List<RenderNode>(
            modifiers.Select(modifier => ReadModifier(emitted, modifier))
        );

        if (children is not null)
        {
            body.AddRange(ReadInScope(new NodeScope(name?.ValueText, emitted), children));
        }

        return new ElementNode(factory.Expression.ToString(), emitted, body);
    }

    /// <summary>Reads <paramref name="children" /> with <paramref name="scope" /> open, as a stack.</summary>
    private List<RenderNode> ReadInScope(NodeScope scope, StatementSyntax children)
    {
        _scopes.Add(scope);
        _elements.Push(scope.Variable ?? scope.Emitted);

        var nodes = ReadEmbedded(children);

        _elements.Pop();
        _scopes.RemoveAt(_scopes.Count - 1);

        return nodes;
    }

    /// <summary>
    /// The chain <paramref name="expression" /> is, if any: its modifier calls in call order, rooted at
    /// a node factory call or at the variable of an open scope.
    /// </summary>
    private NodeChain? NodeChainOf(ExpressionSyntax expression)
    {
        var modifiers = new List<InvocationExpressionSyntax>();
        var current = expression;

        while (
            current
                is InvocationExpressionSyntax
                {
                    Expression: MemberAccessExpressionSyntax member
                } call
            && IsModifier(call)
        )
        {
            modifiers.Insert(0, call);
            current = member.Expression;
        }

        if (
            current is InvocationExpressionSyntax factory
            && _calls.Classify(factory).Kind == RenderCallKind.NodeFactory
        )
        {
            return new NodeChain(factory, null, modifiers);
        }

        var scope =
            current is IdentifierNameSyntax variable && modifiers.Count > 0
                ? OpenScope(variable)
                : null;

        return scope is null ? null : new NodeChain(null, scope, modifiers);
    }

    private NodeScope? OpenScope(IdentifierNameSyntax variable) =>
        _scopes.LastOrDefault(scope => scope.Variable == variable.Identifier.ValueText);

    private bool IsModifier(InvocationExpressionSyntax call) =>
        _calls.Classify(call).Kind == RenderCallKind.Modifier;

    /// <summary>
    /// A statement that configures an open scope's element (<c>if (c) { row.Hidden(true); }</c>) must
    /// be read even when it builds no node, or its modifiers would be copied as written.
    /// </summary>
    private bool ConfiguresAScope(StatementSyntax statement) =>
        statement
            .DescendantNodes(node =>
                node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)
            )
            .OfType<InvocationExpressionSyntax>()
            .Any(call =>
                call.Expression
                    is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax receiver }
                && OpenScope(receiver) is not null
                && IsModifier(call)
            );

    /// <summary>
    /// A modifier as a node: an event extension called on the element, or a property write (bound
    /// when dynamic). Callers pass only calls classified as modifiers.
    /// </summary>
    private RenderNode ReadModifier(string element, InvocationExpressionSyntax call)
    {
        _readCalls.Add(call);

        var method = (IMethodSymbol)model.GetSymbolInfo(call, cancellation).Symbol!;
        var modifier = MetanuiSymbols.ReadNodeModifier(method)!;

        if (modifier.Kind == NodeModifierKind.Event)
        {
            var arguments = call
                .ArgumentList.Arguments.Select(argument => argument.ToString())
                .Prepend(element);

            return new VerbatimNode($"{modifier.Target}({string.Join(", ", arguments)});");
        }

        var (setup, value) = ModifierValue(method, call.ArgumentList.Arguments[0].Expression);
        var write = new AssignNode($"{element}.{modifier.Target}", value);

        return setup is null ? write : new SequenceNode([setup, write]);
    }

    /// <summary>
    /// The value a property modifier writes, and the statement that evaluates its argument once when
    /// the argument is not a plain name:
    /// <list type="bullet">
    /// <item>a plain value is read as usual (dynamic when it reads reactive state);</item>
    /// <item>a signal or computed gives its <c>Value</c>, always bound;</item>
    /// <item>a reader is inlined when it is a lambda with an expression body, and called otherwise,
    /// always bound.</item>
    /// </list>
    /// </summary>
    private (VerbatimNode? Setup, RenderExpression Value) ModifierValue(
        IMethodSymbol modifier,
        ExpressionSyntax argument
    )
    {
        var parameter = modifier.Parameters[0].Type;

        if (parameter is INamedTypeSymbol cell && MetanuiSymbols.IsReactiveCell(cell))
        {
            var (setup, operand) = EvaluatedOnce(parameter, argument);

            return (setup, new RenderExpression($"{operand}.Value", isDynamic: true));
        }

        if (MetanuiSymbols.IsReader(parameter))
        {
            if (
                argument is ParenthesizedLambdaExpressionSyntax
                {
                    ParameterList.Parameters.Count: 0,
                    ExpressionBody: { } body
                }
            )
            {
                return (null, new RenderExpression(body.ToString(), isDynamic: true));
            }

            var (setup, reader) = EvaluatedOnce(parameter, argument);

            return (setup, new RenderExpression($"{reader}()", isDynamic: true));
        }

        return (null, ReadExpression(argument));
    }

    /// <summary>
    /// <paramref name="argument" /> as an operand that the binding can evaluate on every run: a plain
    /// name as written, anything else (a call, a block lambda) in a local declared before the binding,
    /// so it is evaluated once, as C# evaluates an argument.
    /// </summary>
    private (VerbatimNode? Setup, string Operand) EvaluatedOnce(
        ITypeSymbol type,
        ExpressionSyntax argument
    )
    {
        if (
            argument
            is IdentifierNameSyntax
                or MemberAccessExpressionSyntax
                {
                    Expression: IdentifierNameSyntax or ThisExpressionSyntax
                }
        )
        {
            return (null, argument.ToString());
        }

        var local = $"__value{_nextValue++}";

        // Fully qualified, as the parameter declares it, so the local's type resolves in Build whatever
        // the component file imports.
        var declared = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        return (new VerbatimNode($"{declared} {local} = {argument};"), local);
    }

    /// <summary>MUI0018: <c>using var box = Box();</c>, whose children would be the rest of the block.</summary>
    private VariableDeclaratorSyntax? NodeUsingDeclaration(StatementSyntax statement) =>
        statement is LocalDeclarationStatementSyntax declaration
        && !declaration.UsingKeyword.IsKind(SyntaxKind.None)
            ? declaration.Declaration.Variables.FirstOrDefault(variable =>
                variable.Initializer?.Value is { } value && NodeChainOf(value)?.Factory is not null
            )
            : null;

    /// <summary>
    /// MUI0017: a scope variable is a node in <c>Render</c> but the platform element in <c>Build</c>, so
    /// any use other than receiving a modifier would change type.
    /// </summary>
    private void ReportEscapingScopeVariables()
    {
        foreach (var (local, scope) in _scopeVariables)
        {
            var escapes = scope
                .Statement.DescendantNodes()
                .OfType<IdentifierNameSyntax>()
                .Where(identifier => IsEscape(identifier, local));

            foreach (var escape in escapes)
            {
                Add(GeneratorDiagnostics.ScopeVariableEscapes, escape, local.Name);
            }
        }
    }

    /// <summary>The name check comes first, so the semantic model is asked only about candidates.</summary>
    private bool IsEscape(IdentifierNameSyntax identifier, ILocalSymbol local) =>
        identifier.Identifier.ValueText == local.Name
        && !IsModifierReceiver(identifier)
        && SymbolEqualityComparer.Default.Equals(
            model.GetSymbolInfo(identifier, cancellation).Symbol,
            local
        );

    private bool IsModifierReceiver(IdentifierNameSyntax identifier) =>
        identifier.Parent
            is MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax call } member
        && member.Expression == identifier
        && IsModifier(call);

    /// <summary>An open <c>using</c> scope: its variable as written in <c>Render</c> (if any) and its name in <c>Build</c>.</summary>
    private sealed class NodeScope(string? variable, string emitted)
    {
        public string? Variable { get; } = variable;

        public string Emitted { get; } = emitted;
    }

    /// <summary>A node chain: rooted at a node factory call, or at an open scope's variable, with its modifiers.</summary>
    private sealed class NodeChain(
        InvocationExpressionSyntax? factory,
        NodeScope? scope,
        IReadOnlyList<InvocationExpressionSyntax> modifiers
    )
    {
        public InvocationExpressionSyntax? Factory { get; } = factory;

        public NodeScope? Scope { get; } = scope;

        public IReadOnlyList<InvocationExpressionSyntax> Modifiers { get; } = modifiers;
    }
}
