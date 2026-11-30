using Metano.Annotations;

namespace Metanui.Ui;

/// <summary>
/// Marks a generated node modifier with what it does to the element, which is what the render
/// generator writes into <c>Build</c>: the <see cref="Kind" /> and its <see cref="Target" />.
/// </summary>
/// <param name="kind">What the modifier sets.</param>
/// <param name="target">
/// The property name (<c>TextContent</c>), or the fully qualified event extension
/// (<c>global::Metanui.Ui.Web.HtmlEvents.OnClick</c>).
/// </param>
[Ignore]
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class NodeModifierAttribute(NodeModifierKind kind, string target) : Attribute
{
    public NodeModifierKind Kind { get; } = kind;

    public string Target { get; } = target;
}

/// <summary>What a node modifier sets on its element.</summary>
[Ignore]
public enum NodeModifierKind
{
    /// <summary>A settable property of the element: written, or bound when dynamic.</summary>
    Property,

    /// <summary>An event extension (<c>OnClick</c>): called on the element with the handler.</summary>
    Event,
}
