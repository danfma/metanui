using Microsoft.CodeAnalysis;

namespace Metanui.Ui.Generators;

/// <summary>What the generator and its analyzer report instead of letting code run wrong.</summary>
internal static class GeneratorDiagnostics
{
    private const string Category = "Metanui.Render";

    public static readonly DiagnosticDescriptor UnsupportedStatement = Error(
        "MUI0001",
        "Statement not supported in Render",
        "A '{0}' that builds nodes is not supported in Render; use foreach, if or a builder lambda"
    );

    public static readonly DiagnosticDescriptor UnnamedComponentArgument = Error(
        "MUI0002",
        "Component argument must name a property",
        "Every argument of a call to '{0}' must be named after one of its settable properties"
    );

    public static readonly DiagnosticDescriptor NotPartial = Error(
        "MUI0003",
        "Component with Render must be partial",
        "'{0}' must be partial (with every type it is nested in) for the generator to add Build"
    );

    public static readonly DiagnosticDescriptor RenderNotIgnored = Error(
        "MUI0004",
        "Render override must carry [Ignore]",
        "'{0}' overrides Render without [Ignore], so Metano would transpile it; add [Ignore] (Metano #856: not inherited yet)"
    );

    public static readonly DiagnosticDescriptor UnreadRenderOnlyCall = Error(
        "MUI0005",
        "Render-only call the generator cannot rewrite",
        "'{0}' is in code the generator copies as written (a lambda it does not read, a local declaration), so it would throw or do nothing; move it into a builder lambda, an if or a foreach"
    );

    public static readonly DiagnosticDescriptor MisplacedKeyedBy = Error(
        "MUI0006",
        "KeyedBy only keys a foreach",
        "'{0}' is only valid as the source of a foreach that builds nodes: foreach (var item in items.KeyedBy(item => item.Id))"
    );

    public static readonly DiagnosticDescriptor RenderOnlyCall = Error(
        "MUI0007",
        "Render-only member called outside Render",
        "'{0}' may only be called in a component's Render override; it throws if it runs"
    );

    public static readonly DiagnosticDescriptor JumpOutOfLiftedBody = Error(
        "MUI0008",
        "Jump out of a foreach or dynamic if body",
        "'{0}' leaves the body of a foreach or of an if on reactive state, which runs as a lambda; restructure without it"
    );

    public static readonly DiagnosticDescriptor SelfCall = Error(
        "MUI0009",
        "Component calls itself as a function",
        "'{0}' cannot call itself as a function in its own Render; write {0}.Create(...) instead"
    );

    public static readonly DiagnosticDescriptor GenericComponentCall = Error(
        "MUI0010",
        "Generic component called as a function",
        "Generic component '{0}' cannot be called as a function yet; write {0}<...>.Create(...) instead"
    );

    public static readonly DiagnosticDescriptor ForEachSourceNotList = Error(
        "MUI0011",
        "foreach source must be a list",
        "The source of a foreach that builds nodes must be an IReadOnlyList<T> (For keeps items by position and key): materialise '{0}', for example with ToList()"
    );

    public static readonly DiagnosticDescriptor PreprocessorDirective = Error(
        "MUI0012",
        "Preprocessor directive in Render",
        "The Render of '{0}' contains a preprocessor directive, which the generator cannot keep; move the conditional code out of Render"
    );

    public static readonly DiagnosticDescriptor ConvertedForEachItem = Error(
        "MUI0013",
        "foreach variable converts the item",
        "'{0}' has an explicit type that converts each item, which For cannot keep; declare it with var or convert inside the body"
    );

    public static readonly DiagnosticDescriptor NullableForEachItem = Error(
        "MUI0014",
        "Nullable foreach item without a key",
        "The items of '{0}' may be null, so they cannot key the list themselves; use KeyedBy(...) with a non-null key"
    );

    public static readonly DiagnosticDescriptor NodesNotPartial = Error(
        "MUI0015",
        "Node factory class must be a top-level partial class",
        "'{0}' is marked [RenderNodes], so it must be a top-level, non-generic partial class for the generator to add its node factories"
    );

    public static readonly DiagnosticDescriptor SurfaceClash = Error(
        "MUI0019",
        "Node surface member repeats another",
        "The node surface already has '{0}' (a property, an event extension or an element type with the same name), so this one is left out; rename the extension or the type"
    );

    public static readonly DiagnosticDescriptor ScopeVariableEscapes = Error(
        "MUI0017",
        "Node scope variable used as a value",
        "'{0}' names a node only inside Render; in Build it is the platform element, so it may only receive modifiers ({0}.Modifier(...)); use the builder lambda to work with the element"
    );

    public static readonly DiagnosticDescriptor UsingDeclarationNode = Error(
        "MUI0018",
        "Node in a using declaration",
        "A using declaration ('using var {0} = ...') leaves the node's children ambiguous; write using (var {0} = ...) {{ children }}"
    );

    private static DiagnosticDescriptor Error(string id, string title, string message) =>
        new(id, title, message, Category, DiagnosticSeverity.Error, isEnabledByDefault: true);
}
