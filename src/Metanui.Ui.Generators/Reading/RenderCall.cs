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

    /// <summary>Spike: a render-only element scope, <c>using (Box(out var box)) { ... }</c>.</summary>
    ScopedElement,

    /// <summary>A text node: <c>View.Text(...)</c>.</summary>
    Text,

    /// <summary>A component called as a function: <c>Counter(label: "x")</c>.</summary>
    Component,

    /// <summary>Another render-only member (<c>KeyedBy</c>), valid only where the reader expects it.</summary>
    RenderOnly,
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
    public bool BuildsNodes => Kind is not (RenderCallKind.Other or RenderCallKind.RenderOnly);

    /// <summary>The call would throw or do nothing if it ran as written, so it must be rewritten.</summary>
    public bool MustBeRewritten =>
        Kind
            is RenderCallKind.TextElement
                or RenderCallKind.ScopedElement
                or RenderCallKind.Component
                or RenderCallKind.RenderOnly;

    public static RenderCall Of(RenderCallKind kind) => new(kind, null, null);

    public static RenderCall ForElement(LambdaExpressionSyntax builder) =>
        new(RenderCallKind.Element, builder, null);

    public static RenderCall ForComponent(ComponentShape component) =>
        new(RenderCallKind.Component, null, component);
}
