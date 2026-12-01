using System.Collections.Generic;

namespace Metanui.Ui.Generators.Ir;

/// <summary>
/// One step of a component's render, independent of the emitted runtime calls. Expressions and
/// copied statements are opaque C# text whose dynamism the front-end has already decided, so another
/// front-end (markup) must produce C# fragments too.
/// </summary>
internal abstract class RenderNode { }

/// <summary>A statement copied as written: setup code, event wiring, anything with no node.</summary>
internal sealed class VerbatimNode(string code) : RenderNode
{
    public string Code { get; } = code;
}

/// <summary>Several nodes from one statement, emitted in order: <c>row.Hidden(h).ClassName(c);</c>.</summary>
internal sealed class SequenceNode(IReadOnlyList<RenderNode> nodes) : RenderNode
{
    public IReadOnlyList<RenderNode> Nodes { get; } = nodes;
}

/// <summary>A platform element built by a builder lambda: <c>Div(d =&gt; { ... })</c>.</summary>
internal sealed class ElementNode(string factory, string variable, IReadOnlyList<RenderNode> body)
    : RenderNode
{
    public string Factory { get; } = factory;

    public string Variable { get; } = variable;

    public IReadOnlyList<RenderNode> Body { get; } = body;
}

/// <summary>A platform element holding only text: <c>P($"Count: {count.Value}")</c>.</summary>
internal sealed class TextElementNode(string factory, RenderExpression text) : RenderNode
{
    public string Factory { get; } = factory;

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

/// <summary>
/// A <c>foreach</c> that builds nodes: one rendering per item, kept across changes. Keyed by the item
/// itself, or by <see cref="Key" /> (<c>KeyedBy(entry =&gt; entry.Id)</c>).
/// </summary>
internal sealed class ForEachNode(
    string item,
    RenderExpression source,
    string? key,
    IReadOnlyList<RenderNode> body
) : RenderNode
{
    public string Item { get; } = item;

    public RenderExpression Source { get; } = source;

    /// <summary>The key selector lambda as written, or null to key by the item.</summary>
    public string? Key { get; } = key;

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
internal sealed class ComponentArgument(
    string property,
    bool isProp,
    RenderExpression value,
    IReadOnlyList<RenderNode>? body = null
)
{
    public string Property { get; } = property;

    /// <summary>The property is a <c>Prop&lt;T&gt;</c>, so a dynamic value becomes <c>Live(...)</c>.</summary>
    public bool IsProp { get; } = isProp;

    public RenderExpression Value { get; } = value;

    /// <summary>
    /// The children, for <c>Content</c>: the argument's lambda read as a render body, so its nodes are
    /// rewritten like the rest of <c>Render</c>. Null for any other argument.
    /// </summary>
    public IReadOnlyList<RenderNode>? Body { get; } = body;
}

/// <summary>
/// A call on an element that reads reactive state (<c>box.SetAttribute("title", name.Value)</c>): bound, so it
/// runs again when what it read changes, as a property write is.
/// </summary>
internal sealed class BoundCallNode(string code) : RenderNode
{
    public string Code { get; } = code;
}

/// <summary>A C# expression and whether it reads reactive state when evaluated.</summary>
internal sealed class RenderExpression(string code, bool isDynamic)
{
    public string Code { get; } = code;

    public bool IsDynamic { get; } = isDynamic;
}
