namespace Metanui.Ui.Generators.Symbols;

/// <summary>What a node modifier sets, read from its <c>[NodeModifier]</c>.</summary>
internal sealed class NodeModifier(NodeModifierKind kind, string target)
{
    public NodeModifierKind Kind { get; } = kind;

    /// <summary>The property name, or the fully qualified event extension.</summary>
    public string Target { get; } = target;
}

/// <summary>Mirrors <c>Metanui.Ui.NodeModifierKind</c>: the generator does not reference the runtime.</summary>
internal enum NodeModifierKind
{
    Property,
    Event,
}
