using System.Collections.Generic;

namespace Metanui.Ui.Generators.Ir;

/// <summary>
/// One step of a component's render, independent of the source syntax (the C# <c>Render</c> today, a
/// markup front-end later) and of the emitted runtime calls.
/// </summary>
internal abstract class RenderNode { }

/// <summary>A statement copied as written: setup code, event wiring, anything with no node.</summary>
internal sealed class VerbatimNode(string code) : RenderNode
{
    public string Code { get; } = code;
}

/// <summary>A platform element built by a builder lambda: <c>Div(d =&gt; { ... })</c>.</summary>
internal sealed class ElementNode(
    string factory,
    ElementShape? shape,
    string variable,
    IReadOnlyList<RenderNode> body
) : RenderNode
{
    public string Factory { get; } = factory;

    public ElementShape? Shape { get; } = shape;

    public string Variable { get; } = variable;

    public IReadOnlyList<RenderNode> Body { get; } = body;
}

/// <summary>A platform element holding only text: <c>P($"Count: {count.Value}")</c>.</summary>
internal sealed class TextElementNode(string factory, ElementShape? shape, RenderExpression text)
    : RenderNode
{
    public string Factory { get; } = factory;

    public ElementShape? Shape { get; } = shape;

    public RenderExpression Text { get; } = text;
}

/// <summary>A text node at the insertion point: <c>Text($"...")</c>.</summary>
internal sealed class TextNode(RenderExpression text) : RenderNode
{
    public RenderExpression Text { get; } = text;
}

/// <summary>A write to a platform property: <c>d.ClassName = active.Value ? "on" : "off"</c>.</summary>
internal sealed class AssignNode(string target, RenderExpression value) : RenderNode
{
    public string Target { get; } = target;

    public RenderExpression Value { get; } = value;
}

/// <summary>A <c>foreach</c> that builds nodes: one rendering per item, kept across changes.</summary>
internal sealed class ForEachNode(
    string item,
    RenderExpression source,
    IReadOnlyList<RenderNode> body
) : RenderNode
{
    public string Item { get; } = item;

    public RenderExpression Source { get; } = source;

    public IReadOnlyList<RenderNode> Body { get; } = body;
}

/// <summary>An <c>if</c> that builds nodes: one branch at a time, swapped when the condition changes.</summary>
internal sealed class IfNode(
    RenderExpression condition,
    IReadOnlyList<RenderNode> then,
    IReadOnlyList<RenderNode>? otherwise
) : RenderNode
{
    public RenderExpression Condition { get; } = condition;

    public IReadOnlyList<RenderNode> Then { get; } = then;

    public IReadOnlyList<RenderNode>? Otherwise { get; } = otherwise;
}

/// <summary>A component used as a function: <c>Counter(label: "Solo", onRemove: Remove)</c>.</summary>
internal sealed class ComponentNode(string type, IReadOnlyList<ComponentArgument> arguments)
    : RenderNode
{
    public string Type { get; } = type;

    public IReadOnlyList<ComponentArgument> Arguments { get; } = arguments;
}

/// <summary>One named argument of a component call, bound to the property it sets.</summary>
internal sealed class ComponentArgument(string property, bool isProp, RenderExpression value)
{
    public string Property { get; } = property;

    /// <summary>The property is a <c>Prop&lt;T&gt;</c>, so a dynamic value becomes <c>Live(...)</c>.</summary>
    public bool IsProp { get; } = isProp;

    public RenderExpression Value { get; } = value;
}

/// <summary>A C# expression and whether it reads reactive state when evaluated.</summary>
internal sealed class RenderExpression(string code, bool isDynamic)
{
    public string Code { get; } = code;

    public bool IsDynamic { get; } = isDynamic;
}

/// <summary>
/// What the flat back-end needs to create an element without its builder lambda: the factory's
/// owner (which provides <c>New&lt;T&gt;(tag)</c>), the element type and the tag.
/// </summary>
/// <remarks>Spike convention: the tag is the factory name in lower case (<c>Div</c> is <c>div</c>).</remarks>
internal sealed class ElementShape(string owner, string elementType, string tag)
{
    public string Owner { get; } = owner;

    public string ElementType { get; } = elementType;

    public string Tag { get; } = tag;
}
