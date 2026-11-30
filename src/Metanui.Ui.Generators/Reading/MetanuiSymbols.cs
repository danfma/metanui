using System.Linq;
using Microsoft.CodeAnalysis;

namespace Metanui.Ui.Generators.Reading;

/// <summary>Recognises the runtime's symbols (names in <see cref="RuntimeNames" />).</summary>
internal static class MetanuiSymbols
{
    public static bool IsInUi(ISymbol symbol) =>
        symbol.ContainingNamespace?.ToDisplayString() == RuntimeNames.UiNamespace;

    /// <summary>
    /// Whether <paramref name="type" /> is a concrete component of itself
    /// (<c>X : Component&lt;X&gt;</c>, maybe through an abstract base): <c>X.Create</c> then mounts an
    /// <c>X</c>.
    /// </summary>
    public static bool IsComponent(INamedTypeSymbol type) =>
        !type.IsAbstract
        && SelfType(type) is { } self
        && SymbolEqualityComparer.Default.Equals(self, type);

    /// <summary>A <c>Signal&lt;T&gt;</c>, <c>Computed&lt;T&gt;</c> or <c>Prop&lt;T&gt;</c>: its <c>Value</c> is a reactive read.</summary>
    public static bool IsReactiveCell(INamedTypeSymbol type) =>
        type.OriginalDefinition is { Arity: 1 } definition
        && (
            (
                definition.Name is "Signal" or "Computed"
                && IsIn(definition, RuntimeNames.ReactiveNamespace)
            ) || (definition.Name == "Prop" && IsInUi(definition))
        );

    /// <summary>The <c>T</c> of a <c>Prop&lt;T&gt;</c>, or null.</summary>
    public static ITypeSymbol? PropValueType(ITypeSymbol type) =>
        type is INamedTypeSymbol { Name: "Prop", Arity: 1 } prop && IsInUi(prop)
            ? prop.TypeArguments[0]
            : null;

    public static bool IsRenderOnly(IMethodSymbol method) =>
        method
            .GetAttributes()
            .Any(attribute => HasName(attribute, RuntimeNames.RenderOnlyAttribute));

    public static bool IsIgnored(ISymbol symbol) =>
        symbol.GetAttributes().Any(attribute => HasName(attribute, RuntimeNames.IgnoreAttribute));

    /// <summary>A builder lambda's delegate type: <c>System.Action&lt;T&gt;</c>.</summary>
    public static bool IsBuilder(ITypeSymbol type) =>
        type is INamedTypeSymbol { Name: "Action", Arity: 1 } action && IsIn(action, "System");

    /// <summary>A <c>Render</c> override of a component: the declarative source the generator reads.</summary>
    public static bool IsRenderOverride(IMethodSymbol method) =>
        method is { Name: RuntimeNames.RenderMethod, IsOverride: true, Parameters.Length: 0 }
        && method.ContainingType is { } type
        && IsComponent(type);

    private static INamedTypeSymbol? SelfType(INamedTypeSymbol type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current is { Name: "Component", Arity: 1 } && IsInUi(current))
            {
                return current.TypeArguments[0] as INamedTypeSymbol;
            }
        }

        return null;
    }

    private static bool IsIn(ISymbol symbol, string ns) =>
        symbol.ContainingNamespace?.ToDisplayString() == ns;

    private static bool HasName(AttributeData attribute, string metadataName) =>
        attribute.AttributeClass?.ToDisplayString() == metadataName;
}
