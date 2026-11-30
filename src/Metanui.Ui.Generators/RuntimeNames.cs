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

    public const string IgnoreAttribute = "Metano.Annotations.IgnoreAttribute";

    public const string RenderMethod = "Render";

    /// <summary>The <c>View</c> entry points the generated <c>Build</c> calls, fully qualified.</summary>
    public const string View = "global::Metanui.Ui.View";

    /// <summary>What a generated component stub carries: Metano skips it, and only <c>Render</c> may call it.</summary>
    public const string StubAttributes =
        "[global::Metano.Annotations.Ignore, global::Metanui.Ui.RenderOnly]";

    public const string RenderOnlyException = "global::Metanui.Ui.RenderOnlyException";
}
