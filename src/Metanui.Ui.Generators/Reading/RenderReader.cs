using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Metanui.Ui.Generators.Equality;
using Metanui.Ui.Generators.Ir;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Metanui.Ui.Generators.Reading;

/// <summary>
/// The C# front-end: reads the body of a component's <c>Render</c> override into render nodes.
/// </summary>
/// <remarks>
/// A statement that holds a node call is read: an expression statement (an element, a text, a
/// component call, or an assignment to an element's property), an <c>if</c> or a <c>foreach</c>.
/// Other statements are copied as written, and any render-only call left in them is reported, since
/// it would throw or do nothing if it ran.
/// </remarks>
internal sealed class RenderReader(
    SemanticModel model,
    INamedTypeSymbol component,
    CancellationToken cancellation
)
{
    private readonly RenderCallClassifier _calls = new(model, cancellation);

    private readonly List<EquatableDiagnostic> _diagnostics = [];

    /// <summary>The calls turned into nodes; any other render-only call is reported.</summary>
    private readonly HashSet<InvocationExpressionSyntax> _readCalls = [];

    /// <summary>The builder-lambda parameters in scope: an assignment to one of their properties is a binding.</summary>
    private readonly Stack<string> _elements = new();

    private int _nextScope;

    /// <summary>A jump nested in two lifted bodies (an if inside a foreach) is reported once.</summary>
    private readonly HashSet<StatementSyntax> _reportedJumps = [];

    public IReadOnlyList<EquatableDiagnostic> Diagnostics => _diagnostics;

    /// <summary>The components the render calls, which need a stub in its partial.</summary>
    public IEnumerable<ComponentShape> CalledComponents =>
        _calls.Components.Where(shape => shape.Name != component.Name && !shape.IsGeneric);

    /// <summary>Reads a <c>Render</c> body, a block or an expression body (<c>=&gt; Box(...)</c>).</summary>
    public IReadOnlyList<RenderNode> Read(MethodDeclarationSyntax render)
    {
        IReadOnlyList<RenderNode> nodes = render switch
        {
            { Body: { } block } => ReadStatements(block.Statements),
            { ExpressionBody.Expression: var expression } => [ReadExpressionStatement(expression)],
            _ => [],
        };

        ReportDirectives(render);
        ReportUnreadCalls(render);

        return nodes;
    }

    private List<RenderNode> ReadStatements(IEnumerable<StatementSyntax> statements) =>
        [.. statements.Select(ReadStatement)];

    private RenderNode ReadStatement(StatementSyntax statement)
    {
        cancellation.ThrowIfCancellationRequested();

        if (statement is ExpressionStatementSyntax expression)
        {
            return ReadExpressionStatement(expression.Expression);
        }

        if (statement is LocalDeclarationStatementSyntax || !_calls.BuildsNodes(statement))
        {
            return Verbatim(statement);
        }

        return statement switch
        {
            UsingStatementSyntax scope when ReadScope(scope) is { } element => element,
            ForEachStatementSyntax loop => ReadForEach(loop),
            IfStatementSyntax branch => ReadIf(branch),
            _ => Unsupported(statement),
        };
    }

    private RenderNode ReadExpressionStatement(ExpressionSyntax expression) =>
        NodeChain(expression) is { } nodes
            ? ReadChain(nodes.Root, nodes.Modifiers, null, null)
            : ReadPlainExpressionStatement(expression);

    private RenderNode ReadPlainExpressionStatement(ExpressionSyntax expression) =>
        expression switch
        {
            InvocationExpressionSyntax call => ReadCall(call),
            AssignmentExpressionSyntax write when IsElementPropertyWrite(write) => new AssignNode(
                write.Left.ToString(),
                ReadExpression(write.Right)
            ),
            _ => new VerbatimNode(expression.ToString() + ";"),
        };

    private RenderNode ReadCall(InvocationExpressionSyntax call)
    {
        var classified = _calls.Classify(call);

        if (classified.BuildsNodes)
        {
            _readCalls.Add(call);
        }

        return classified.Kind switch
        {
            RenderCallKind.Component => ReadComponent(call, classified.Component!),
            RenderCallKind.Element => ReadElement(call, classified.Builder!),
            RenderCallKind.Text => new TextNode(
                ReadExpression(call.ArgumentList.Arguments[0].Expression)
            ),
            RenderCallKind.TextElement => new TextElementNode(
                call.Expression.ToString(),
                ReadExpression(call.ArgumentList.Arguments[0].Expression)
            ),
            _ => new VerbatimNode(call.ToString() + ";"),
        };
    }

    private ElementNode ReadElement(InvocationExpressionSyntax call, LambdaExpressionSyntax lambda)
    {
        var parameter = BuilderParameter(lambda);

        _elements.Push(parameter.ValueText);

        var body = lambda.Body switch
        {
            BlockSyntax block => ReadStatements(block.Statements),
            ExpressionSyntax expression => [ReadExpressionStatement(expression)],
            _ => [],
        };

        _elements.Pop();

        return new ElementNode(call.Expression.ToString(), parameter.Text, body);
    }

    /// <summary>
    /// Spike (fluent nodes): <c>using (var box = Box().ClassName("x")) { ... }</c> or
    /// <c>using (Box()) { ... }</c> is the element <c>Box(box =&gt; { box.ClassName = "x"; ... })</c>.
    /// </summary>
    private ElementNode? ReadScope(UsingStatementSyntax scope)
    {
        var (chain, name) = scope switch
        {
            { Declaration.Variables: { Count: 1 } variables }
                when variables[0].Initializer is { } initializer => (
                initializer.Value,
                (SyntaxToken?)variables[0].Identifier
            ),
            { Expression: { } expression } => (expression, null),
            _ => (null, null),
        };

        if (chain is null || NodeChain(chain) is not { } nodes)
        {
            return null;
        }

        return ReadChain(nodes.Root, nodes.Modifiers, name, scope.Statement);
    }

    /// <summary>
    /// Spike (fluent nodes): a chain <c>Box().A(x).B(y)</c> whose root is a render-only node factory,
    /// with its modifiers in call order.
    /// </summary>
    private (
        InvocationExpressionSyntax Root,
        List<InvocationExpressionSyntax> Modifiers
    )? NodeChain(ExpressionSyntax expression)
    {
        var modifiers = new List<InvocationExpressionSyntax>();
        var current = expression;

        while (
            current
                is InvocationExpressionSyntax
                {
                    Expression: MemberAccessExpressionSyntax member
                } call
            && !IsNodeFactory(call)
        )
        {
            modifiers.Insert(0, call);
            current = member.Expression;
        }

        return current is InvocationExpressionSyntax root && IsNodeFactory(root)
            ? (root, modifiers)
            : null;
    }

    private bool IsNodeFactory(InvocationExpressionSyntax call) =>
        call.ArgumentList.Arguments.Count == 0
        && _calls.Classify(call).Kind == RenderCallKind.ScopedElement;

    /// <summary>
    /// The element of a node chain: each modifier naming a settable property of the element becomes a
    /// property write (a signal or a reader argument is dynamic); any other modifier (an event) is
    /// called on the element as written. <paramref name="children" />, if any, follow.
    /// </summary>
    private ElementNode ReadChain(
        InvocationExpressionSyntax root,
        List<InvocationExpressionSyntax> modifiers,
        SyntaxToken? name,
        StatementSyntax? children
    )
    {
        _readCalls.Add(root);

        var variable = name?.Text ?? $"__scope{_nextScope++}";
        var element = NodeElementType(root);
        var body = new List<RenderNode>();

        foreach (var modifier in modifiers)
        {
            body.Add(ReadModifier(variable, element, modifier));
        }

        if (children is not null)
        {
            _elements.Push(name?.ValueText ?? variable);
            body.AddRange(ReadEmbedded(children));
            _elements.Pop();
        }

        return new ElementNode(FactoryName(root), variable, body);
    }

    private RenderNode ReadModifier(
        string variable,
        ITypeSymbol? element,
        InvocationExpressionSyntax modifier
    )
    {
        var name = ((MemberAccessExpressionSyntax)modifier.Expression).Name.Identifier.ValueText;
        var arguments = modifier.ArgumentList.Arguments;

        if (element is null || !HasSettableProperty(element, name) || arguments.Count != 1)
        {
            return new VerbatimNode($"{variable}.{name}{modifier.ArgumentList};");
        }

        return new AssignNode(
            $"{variable}.{name}",
            ModifierValue(modifier, arguments[0].Expression)
        );
    }

    /// <summary>A value as written (tracked as usual), a signal or computed (its <c>Value</c>), or a reader (its body, or a call).</summary>
    private RenderExpression ModifierValue(
        InvocationExpressionSyntax modifier,
        ExpressionSyntax argument
    )
    {
        var parameter = (model.GetSymbolInfo(modifier, cancellation).Symbol as IMethodSymbol)
            ?.Parameters[0]
            .Type;

        if (parameter is INamedTypeSymbol cell && MetanuiSymbols.IsReactiveCell(cell))
        {
            return new RenderExpression($"{Operand(argument)}.Value", isDynamic: true);
        }

        if (parameter is INamedTypeSymbol { Name: "Func", Arity: 1 })
        {
            return argument is ParenthesizedLambdaExpressionSyntax { ExpressionBody: { } body }
                ? new RenderExpression(body.ToString(), isDynamic: true)
                : new RenderExpression($"{Operand(argument)}()", isDynamic: true);
        }

        return ReadExpression(argument);
    }

    private static string Operand(ExpressionSyntax expression) =>
        expression is IdentifierNameSyntax or MemberAccessExpressionSyntax
            ? expression.ToString()
            : $"({expression})";

    private ITypeSymbol? NodeElementType(InvocationExpressionSyntax root) =>
        model.GetSymbolInfo(root, cancellation).Symbol is IMethodSymbol factory
            ? factory
                .ContainingType.GetMembers(factory.Name)
                .OfType<IMethodSymbol>()
                .Where(sibling =>
                    sibling.Parameters.Length == 1
                    && MetanuiSymbols.IsBuilder(sibling.Parameters[0].Type)
                )
                .Select(sibling => ((INamedTypeSymbol)sibling.Parameters[0].Type).TypeArguments[0])
                .FirstOrDefault()
            : null;

    private static bool HasSettableProperty(ITypeSymbol element, string name) =>
        new[] { element }
            .Concat(element.AllInterfaces)
            .SelectMany(type => type.GetMembers(name).OfType<IPropertySymbol>())
            .Any(property => property.SetMethod is not null);

    private static string FactoryName(InvocationExpressionSyntax root) =>
        root.Expression.ToString();

    private RenderNode ReadComponent(InvocationExpressionSyntax call, ComponentShape shape)
    {
        if (shape.Name == component.Name)
        {
            return DropWithDiagnostic(GeneratorDiagnostics.SelfCall, call, call, shape.Name);
        }

        if (shape.IsGeneric)
        {
            return DropWithDiagnostic(
                GeneratorDiagnostics.GenericComponentCall,
                call,
                call,
                shape.Name
            );
        }

        var arguments = new List<ComponentArgument>();

        foreach (var argument in call.ArgumentList.Arguments)
        {
            if (BindArgument(shape, argument) is { } bound)
            {
                arguments.Add(bound);
            }
        }

        return new ComponentNode(shape.FullName, arguments);
    }

    private ComponentArgument? BindArgument(ComponentShape shape, ArgumentSyntax argument)
    {
        var parameter = argument.NameColon?.Name.Identifier.ValueText;

        if (parameter is null || shape.FindProperty(parameter) is not { } property)
        {
            _diagnostics.Add(
                EquatableDiagnostic.Create(
                    GeneratorDiagnostics.UnnamedComponentArgument,
                    argument,
                    shape.Name
                )
            );

            return null;
        }

        return new ComponentArgument(
            property.Name,
            property.IsProp,
            ReadExpression(argument.Expression)
        );
    }

    private RenderNode ReadForEach(ForEachStatementSyntax loop)
    {
        var (source, key) = ForEachSource(loop.Expression);

        if (!IsReadOnlyList(source))
        {
            return DropWithDiagnostic(
                GeneratorDiagnostics.ForEachSourceNotList,
                loop,
                loop.Expression,
                loop.Expression.ToString()
            );
        }

        if (ItemProblem(loop, key) is { } problem)
        {
            return DropWithDiagnostic(problem, loop, loop.Identifier, loop.Identifier.ValueText);
        }

        ReportJumpsOut(loop.Statement);

        return new ForEachNode(
            loop.Identifier.ValueText,
            ReadExpression(source),
            key,
            ReadEmbedded(loop.Statement)
        );
    }

    /// <summary>
    /// What stops the loop variable from becoming the parameter of <c>For</c>'s render lambda: an
    /// explicit type that converts the item (MUI0013; the lambda would take the item's own type), or
    /// a nullable item without a key (MUI0014; the item is its key, which must not be null).
    /// </summary>
    private DiagnosticDescriptor? ItemProblem(ForEachStatementSyntax loop, string? key)
    {
        var info = model.GetForEachStatementInfo(loop);

        if (!info.ElementConversion.IsIdentity)
        {
            return GeneratorDiagnostics.ConvertedForEachItem;
        }

        return key is null && info.ElementType is { } item && IsNullable(item)
            ? GeneratorDiagnostics.NullableForEachItem
            : null;
    }

    private static bool IsNullable(ITypeSymbol type) =>
        type.NullableAnnotation == NullableAnnotation.Annotated
        || type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;

    /// <summary>The source and the key selector of a <c>foreach</c>: <c>items.KeyedBy(key)</c> or <c>items</c>.</summary>
    private (ExpressionSyntax Source, string? Key) ForEachSource(ExpressionSyntax expression)
    {
        if (!IsKeyedBy(expression, out var keyed, out var source))
        {
            return (expression, null);
        }

        _readCalls.Add(keyed);

        return (source, keyed.ArgumentList.Arguments[0].Expression.ToString());
    }

    /// <summary>Whether <paramref name="expression" /> is <c>source.KeyedBy(key)</c>.</summary>
    private bool IsKeyedBy(
        ExpressionSyntax expression,
        out InvocationExpressionSyntax call,
        out ExpressionSyntax source
    )
    {
        call = (expression as InvocationExpressionSyntax)!;
        source = expression;

        if (
            call
            is not {
                Expression: MemberAccessExpressionSyntax member,
                ArgumentList.Arguments.Count: 1
            }
        )
        {
            return false;
        }

        source = member.Expression;

        return _calls.Classify(call).Kind == RenderCallKind.RenderOnly;
    }

    private IfNode ReadIf(IfStatementSyntax branch)
    {
        var condition = ReadExpression(branch.Condition);

        if (condition.IsDynamic)
        {
            ReportJumpsOut(branch.Statement);

            if (branch.Else is { } otherwise)
            {
                ReportJumpsOut(otherwise.Statement);
            }
        }

        var otherwiseNodes = branch.Else?.Statement switch
        {
            null => null,
            IfStatementSyntax nested => [ReadStatement(nested)],
            var statement => ReadEmbedded(statement),
        };

        return new IfNode(condition, ReadEmbedded(branch.Statement), otherwiseNodes);
    }

    private List<RenderNode> ReadEmbedded(StatementSyntax statement) =>
        statement is BlockSyntax block
            ? ReadStatements(block.Statements)
            : [ReadStatement(statement)];

    private RenderExpression ReadExpression(ExpressionSyntax expression) =>
        new(expression.ToString(), ReactiveReads.Any(model, expression, cancellation));

    /// <summary>An assignment whose target hangs off a builder-lambda parameter (<c>box.Text = ...</c>).</summary>
    private bool IsElementPropertyWrite(AssignmentExpressionSyntax write) =>
        write.IsKind(SyntaxKind.SimpleAssignmentExpression)
        && write.Left is MemberAccessExpressionSyntax target
        && RootIdentifier(target) is { } root
        && _elements.Contains(root);

    private static string? RootIdentifier(ExpressionSyntax expression) =>
        expression switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            MemberAccessExpressionSyntax member => RootIdentifier(member.Expression),
            _ => null,
        };

    /// <summary>The builder lambda's parameter: its text names it in <c>Build</c>, its value text matches reads.</summary>
    private static SyntaxToken BuilderParameter(LambdaExpressionSyntax lambda) =>
        lambda switch
        {
            SimpleLambdaExpressionSyntax simple => simple.Parameter.Identifier,
            ParenthesizedLambdaExpressionSyntax parenthesized => parenthesized
                .ParameterList
                .Parameters[0]
                .Identifier,
            _ => SyntaxFactory.Identifier("_"),
        };

    private bool IsReadOnlyList(ExpressionSyntax source) =>
        model.GetTypeInfo(source, cancellation).Type is { } type
        && (IsReadOnlyListType(type) || type.AllInterfaces.Any(IsReadOnlyListType));

    private static bool IsReadOnlyListType(ITypeSymbol type) =>
        type.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.IReadOnlyList<T>";

    /// <summary>
    /// MUI0008: the body of a <c>foreach</c> or a dynamic <c>if</c> becomes a lambda, so a
    /// <c>return</c>, <c>break</c>, <c>continue</c>, <c>goto</c> or <c>yield</c> leaving it would compile
    /// wrong or change meaning.
    /// </summary>
    private void ReportJumpsOut(StatementSyntax body)
    {
        foreach (var jump in LiftedBodyJumps.Leaving(body).Where(_reportedJumps.Add))
        {
            Add(GeneratorDiagnostics.JumpOutOfLiftedBody, jump, jump.GetFirstToken().Text);
        }
    }

    /// <summary>
    /// MUI0005 and MUI0006: a render-only call the reader did not turn into a node is copied as
    /// written, and would throw or do nothing if it ran.
    /// </summary>
    private void ReportUnreadCalls(MethodDeclarationSyntax render)
    {
        var unread = render
            .DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Where(call => !_readCalls.Contains(call) && _calls.Classify(call).MustBeRewritten);

        foreach (var call in unread)
        {
            var descriptor =
                _calls.Classify(call).Kind == RenderCallKind.RenderOnly
                    ? GeneratorDiagnostics.MisplacedKeyedBy
                    : GeneratorDiagnostics.UnreadRenderOnlyCall;

            Add(descriptor, call, CalledName(call));
        }

        foreach (var group in RenderOnlyMethodGroups(render))
        {
            Add(GeneratorDiagnostics.UnreadRenderOnlyCall, group, group.ToString());
        }
    }

    /// <summary>A render-only method used as a value (<c>Action&lt;string&gt; show = Label;</c>), not called.</summary>
    private IEnumerable<ExpressionSyntax> RenderOnlyMethodGroups(MethodDeclarationSyntax render) =>
        render
            .DescendantNodes()
            .OfType<ExpressionSyntax>()
            .Where(node => node is IdentifierNameSyntax or MemberAccessExpressionSyntax)
            .Where(IsMethodGroupUse)
            .Where(node =>
                model.GetSymbolInfo(node, cancellation).Symbol is IMethodSymbol method
                && MetanuiSymbols.IsRenderOnly(method)
            );

    private static bool IsMethodGroupUse(ExpressionSyntax node) =>
        node.Parent switch
        {
            InvocationExpressionSyntax call => call.Expression != node,
            MemberAccessExpressionSyntax member => member.Expression == node,
            _ => true,
        };

    private static string CalledName(InvocationExpressionSyntax call) =>
        call.Expression switch
        {
            MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText,
            _ => call.Expression.ToString(),
        };

    private RenderNode Unsupported(StatementSyntax statement) =>
        DropWithDiagnostic(
            GeneratorDiagnostics.UnsupportedStatement,
            statement,
            statement,
            statement.Kind().ToString()
        );

    /// <summary>
    /// Reports <paramref name="descriptor" /> at <paramref name="at" /> and drops
    /// <paramref name="dropped" /> from <c>Build</c>; the calls inside it are not reported again.
    /// </summary>
    private VerbatimNode DropWithDiagnostic(
        DiagnosticDescriptor descriptor,
        SyntaxNode dropped,
        SyntaxNodeOrToken at,
        string argument
    )
    {
        Add(descriptor, at, argument);
        _readCalls.UnionWith(dropped.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>());

        return new VerbatimNode($"// {descriptor.Id}: dropped.");
    }

    private void Add(DiagnosticDescriptor descriptor, SyntaxNodeOrToken at, string argument) =>
        _diagnostics.Add(EquatableDiagnostic.Create(descriptor, at, argument));

    /// <summary>
    /// MUI0012: statements are rebuilt one by one, so a preprocessor directive between them would be
    /// dropped or unbalanced.
    /// </summary>
    private void ReportDirectives(MethodDeclarationSyntax render)
    {
        SyntaxNode? body = render.Body ?? (SyntaxNode?)render.ExpressionBody;
        var directive = (body?.DescendantTrivia(descendIntoTrivia: true) ?? []).FirstOrDefault(
            trivia => trivia.IsDirective
        );

        if (directive != default)
        {
            _diagnostics.Add(
                EquatableDiagnostic.Create(
                    GeneratorDiagnostics.PreprocessorDirective,
                    directive.GetStructure()!,
                    component.Name
                )
            );
        }
    }

    private static VerbatimNode Verbatim(StatementSyntax statement) => new(statement.ToString());
}
