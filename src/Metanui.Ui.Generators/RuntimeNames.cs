namespace Metanui.Ui.Generators;

/// <summary>
/// The runtime names the generator reads and writes, in one place: renaming one of them in
/// <c>Metanui.Ui</c>, <c>Metanui.Reactive</c> or <c>Metano.Annotations</c> means changing it here.
/// </summary>
internal static class RuntimeNames
{
    public const string UiNamespace = "Metanui.Ui";

    public const string ReactiveNamespace = "Metanui.Reactive";

    public const string RenderOnlyAttribute = "Metanui.Ui.RenderOnlyAttribute";

    public const string RenderNodesAttribute = "Metanui.Ui.RenderNodesAttribute";

    public const string NodeModifierAttribute = "Metanui.Ui.NodeModifierAttribute";

    /// <summary>
    /// The attributes of every generated node-surface member (without brackets, so more can be listed):
    /// Metano skips it, and only <c>Render</c> may call it.
    /// </summary>
    public const string SurfaceMemberAttributes =
        "global::Metano.Annotations.Ignore, global::Metanui.Ui.RenderOnly";

    /// <summary>What a generated component stub carries: Metano skips it, and only <c>Render</c> may call it.</summary>
    public const string StubAttributes = "[" + SurfaceMemberAttributes + "]";

    /// <summary><c>[NodeModifier]</c> as written in generated source (the metadata name is <see cref="NodeModifierAttribute" />).</summary>
    public const string NodeModifierSourceName = "global::Metanui.Ui.NodeModifier";

    public const string NodeModifierKindSourceName = "global::Metanui.Ui.NodeModifierKind";

    /// <summary>Lets the plain-value overload of a modifier win over the others for <c>null</c> and <c>default</c>.</summary>
    public const string PreferredOverload =
        "global::System.Runtime.CompilerServices.OverloadResolutionPriority(1)";

    public const string IgnoreAttribute = "Metano.Annotations.IgnoreAttribute";

    public const string RenderMethod = "Render";

    public const string KeyedByMethod = "KeyedBy";

    /// <summary>The <c>View</c> entry points the generated <c>Build</c> calls, fully qualified.</summary>
    public const string View = "global::Metanui.Ui.View";

    public const string RenderOnlyException = "global::Metanui.Ui.RenderOnlyException";

    /// <summary>The covariant read interface of <c>Signal</c> and <c>Computed</c>: the reactive form of a modifier.</summary>
    public const string ReactiveReadable = "global::Metanui.Reactive.IReadable";
}
