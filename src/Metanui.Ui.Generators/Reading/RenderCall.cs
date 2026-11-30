using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Metanui.Ui.Generators.Reading;

/// <summary>What a call in <c>Render</c> is, decided once by <see cref="RenderCallClassifier" />.</summary>
internal enum RenderCallKind
{
    /// <summary>Not a node: copied as written.</summary>
    Other,

    /// <summary>A platform element with a builder lambda: <c>Box(box =&gt; ...)</c>.</summary>
    Element,

    /// <summary>A render-only text shortcut: <c>Label("x")</c>.</summary>
    TextElement,

    /// <summary>A text node: <c>View.Text(...)</c>.</summary>
    Text,

    /// <summary>A component called as a function: <c>Counter(label: "x")</c>.</summary>
    Component,

    /// <summary>A no-argument node factory: <c>Box()</c>, the root of a node chain.</summary>
    NodeFactory,

    /// <summary>A node modifier: <c>.ClassName("row")</c>, part of a node chain.</summary>
    Modifier,

    /// <summary><c>KeyedBy</c>, valid only as the source of a <c>foreach</c>.</summary>
    KeyedBy,

    /// <summary>Any other render-only member, which the reader never rewrites.</summary>
    OtherRenderOnly,
}

/// <summary>A classified call: its kind, and the builder lambda or component it involves.</summary>
internal sealed class RenderCall
{
    public static readonly RenderCall Other = new(RenderCallKind.Other, null, null);

    private RenderCall(
        RenderCallKind kind,
        LambdaExpressionSyntax? builder,
        ComponentShape? component
    )
    {
        Kind = kind;
        Builder = builder;
        Component = component;
    }

    public RenderCallKind Kind { get; }

    /// <summary>The builder lambda of an <see cref="RenderCallKind.Element" />.</summary>
    public LambdaExpressionSyntax? Builder { get; }

    /// <summary>The component of a <see cref="RenderCallKind.Component" />.</summary>
    public ComponentShape? Component { get; }

    /// <summary>The call creates nodes, so the statement holding it must be read, not copied.</summary>
    public bool BuildsNodes =>
        Kind
            is RenderCallKind.Element
                or RenderCallKind.TextElement
                or RenderCallKind.Text
                or RenderCallKind.Component
                or RenderCallKind.NodeFactory;

    /// <summary>The call would throw or do nothing if it ran as written, so it must be rewritten.</summary>
    public bool MustBeRewritten =>
        Kind
            is RenderCallKind.TextElement
                or RenderCallKind.Component
                or RenderCallKind.NodeFactory
                or RenderCallKind.Modifier
                or RenderCallKind.KeyedBy
                or RenderCallKind.OtherRenderOnly;

    public static RenderCall Of(RenderCallKind kind) => new(kind, null, null);

    public static RenderCall ForElement(LambdaExpressionSyntax builder) =>
        new(RenderCallKind.Element, builder, null);

    public static RenderCall ForComponent(ComponentShape component) =>
        new(RenderCallKind.Component, null, component);
}
