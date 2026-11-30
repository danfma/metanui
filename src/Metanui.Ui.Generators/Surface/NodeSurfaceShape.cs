using System.Collections.Generic;
using Metanui.Ui.Generators.Symbols;

namespace Metanui.Ui.Generators.Surface;

/// <summary>
/// The fluent node surface of one factory class, as plain data: where it goes, the node factories,
/// and one node interface per element type.
/// </summary>
internal sealed class NodeSurfaceShape(
    string? ns,
    string factoryClass,
    IReadOnlyList<NodeFactoryShape> factories,
    IReadOnlyList<NodeShape> nodes
)
{
    /// <summary>The factory class's namespace, or null for the global namespace.</summary>
    public string? Namespace { get; } = ns;

    public string FactoryClass { get; } = factoryClass;

    public IReadOnlyList<NodeFactoryShape> Factories { get; } = factories;

    public IReadOnlyList<NodeShape> Nodes { get; } = nodes;
}

/// <summary>A no-argument factory (<c>Div()</c>) returning the node of its element type.</summary>
internal sealed class NodeFactoryShape(string name, string node)
{
    public string Name { get; } = name;

    public string Node { get; } = node;
}

/// <summary>The node interface of one element type (<c>HTMLButtonElementNode</c>) and its modifiers.</summary>
internal sealed class NodeShape(string name, string element, IReadOnlyList<ModifierShape> modifiers)
{
    public string Name { get; } = name;

    /// <summary>The element type, fully qualified, for the interface's documentation.</summary>
    public string Element { get; } = element;

    public IReadOnlyList<ModifierShape> Modifiers { get; } = modifiers;
}

/// <summary>
/// One modifier overload: its name and parameters, the <c>[NodeModifier]</c> kind and target it
/// carries, and its documentation.
/// </summary>
internal sealed class ModifierShape
{
    private ModifierShape(
        string name,
        string parameters,
        NodeModifierKind kind,
        string target,
        string documentation,
        bool isPreferred
    )
    {
        Name = name;
        Parameters = parameters;
        Kind = kind;
        Target = target;
        Documentation = documentation;
        IsPreferred = isPreferred;
    }

    public string Name { get; }

    /// <summary>The parameter list as written (<c>string value</c>).</summary>
    public string Parameters { get; }

    public NodeModifierKind Kind { get; }

    /// <summary>The property name, or the fully qualified event extension.</summary>
    public string Target { get; }

    /// <summary>The XML documentation line (without the <c>///</c>).</summary>
    public string Documentation { get; }

    /// <summary>
    /// The plain-value form of a property: preferred in overload resolution, so <c>null</c> and
    /// <c>default</c> pick it instead of being ambiguous with the signal and reader forms.
    /// </summary>
    public bool IsPreferred { get; }

    /// <summary>A property modifier in one value form, documented by the property it sets.</summary>
    public static ModifierShape ForProperty(
        string property,
        string valueType,
        string owner,
        bool isPlainValue
    ) =>
        new(
            property,
            $"{valueType} value",
            NodeModifierKind.Property,
            property,
            $"<inheritdoc cref=\"{owner}.{property}\" />",
            isPlainValue
        );

    /// <summary>An event modifier: the extension's parameters after the element.</summary>
    public static ModifierShape ForEvent(
        string name,
        string parameters,
        string extension,
        string extensionName
    ) =>
        new(
            name,
            parameters,
            NodeModifierKind.Event,
            extension,
            $"<summary>Calls <c>{extensionName}</c> on the element.</summary>",
            isPreferred: false
        );
}
