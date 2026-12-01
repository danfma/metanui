using System.Collections.Generic;
using System.Linq;
using Metanui.Ui.Generators.Equality;
using Metanui.Ui.Generators.Symbols;
using Microsoft.CodeAnalysis;

namespace Metanui.Ui.Generators.Surface;

/// <summary>Reads a <c>[RenderNodes]</c> factory class into its <see cref="NodeSurfaceShape" />.</summary>
/// <remarks>
/// <list type="bullet">
/// <item>A builder factory is a public static <c>void F(Action&lt;TElement&gt;)</c>.</item>
/// <item>A node gets one property modifier per public, non-init settable instance property of its
/// element type and its bases, in three forms: a value, a reactive value (a signal or a computed,
/// through the covariant <c>IReadable&lt;T&gt;</c>), a reader.</item>
/// <item>It gets one event modifier per public, non-generic <c>void</c> extension method declared in
/// the factory class's namespace whose first parameter accepts the element. That namespace is the
/// convention: event extensions live next to the factories (<c>HtmlEvents</c> next to
/// <c>Html</c>).</item>
/// </list>
/// A modifier whose name and parameter types repeat another one on the same node, and a node whose
/// name repeats another node's, are left out and reported (MUI0019), so the surface always compiles.
/// </remarks>
internal sealed class NodeSurfaceReader
{
    private static readonly SymbolDisplayFormat TypeFormat =
        SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
            SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier
                | SymbolDisplayMiscellaneousOptions.UseSpecialTypes
        );

    /// <summary>A parameter as declared: <c>ref</c>/<c>params</c>, type, name and default value.</summary>
    private static readonly SymbolDisplayFormat ParameterFormat = TypeFormat
        .WithParameterOptions(
            SymbolDisplayParameterOptions.IncludeParamsRefOut
                | SymbolDisplayParameterOptions.IncludeType
                | SymbolDisplayParameterOptions.IncludeName
                | SymbolDisplayParameterOptions.IncludeDefaultValue
        )
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers);

    private readonly List<EquatableDiagnostic> _diagnostics = [];

    private readonly SyntaxToken _reportAt;

    private NodeSurfaceReader(SyntaxToken reportAt) => _reportAt = reportAt;

    /// <summary>The surface of <paramref name="factoryClass" />, and the clashes reported at <paramref name="reportAt" />.</summary>
    public static (NodeSurfaceShape Surface, IReadOnlyList<EquatableDiagnostic> Diagnostics) Read(
        INamedTypeSymbol factoryClass,
        SyntaxToken reportAt
    )
    {
        var reader = new NodeSurfaceReader(reportAt);
        var surface = reader.ReadSurface(factoryClass);

        return (surface, reader._diagnostics);
    }

    private NodeSurfaceShape ReadSurface(INamedTypeSymbol factoryClass)
    {
        var builders = factoryClass
            .GetMembers()
            .OfType<IMethodSymbol>()
            .Where(IsBuilderFactory)
            .Select(builder => (Builder: builder, Element: ElementType(builder)))
            .ToList();

        var events = EventExtensions(factoryClass.ContainingNamespace);

        var elements = builders
            .Select(pair => pair.Element)
            .Distinct<ITypeSymbol>(SymbolEqualityComparer.Default)
            .Select(element => (Element: element, Node: Node(element, events)));

        // A node left out as a clash takes its factories with it, so no factory returns another
        // element type's node.
        var kept = DistinctReporting(elements, pair => pair.Node.Name);

        var factories = builders.Where(pair =>
            kept.Any(node => SymbolEqualityComparer.Default.Equals(node.Element, pair.Element))
        );

        return new NodeSurfaceShape(
            factoryClass.ContainingNamespace.IsGlobalNamespace
                ? null
                : factoryClass.ContainingNamespace.ToDisplayString(),
            factoryClass.Name,
            [
                .. factories.Select(pair => new NodeFactoryShape(
                    pair.Builder.Name,
                    NodeName(pair.Element)
                )),
            ],
            [.. kept.Select(pair => pair.Node)]
        );
    }

    private NodeShape Node(ITypeSymbol element, IReadOnlyList<IMethodSymbol> events)
    {
        var modifiers = PropertyModifiers(element).Concat(EventModifiers(element, events));

        return new NodeShape(
            NodeName(element),
            element.ToDisplayString(TypeFormat),
            [
                .. DistinctReporting(modifiers, modifier => modifier.Signature)
                    .Select(modifier => modifier.Shape),
            ]
        );
    }

    /// <summary>The items with a new key, in order; each repeated key is reported (MUI0019) and left out.</summary>
    private List<T> DistinctReporting<T>(IEnumerable<T> items, System.Func<T, string> key)
    {
        var seen = new HashSet<string>();
        var distinct = new List<T>();

        foreach (var item in items)
        {
            if (seen.Add(key(item)))
            {
                distinct.Add(item);
            }
            else
            {
                _diagnostics.Add(
                    EquatableDiagnostic.Create(
                        GeneratorDiagnostics.SurfaceClash,
                        _reportAt,
                        key(item)
                    )
                );
            }
        }

        return distinct;
    }

    private static IEnumerable<(ModifierShape Shape, string Signature)> PropertyModifiers(
        ITypeSymbol element
    ) =>
        SettableProperties(element)
            .SelectMany(property =>
            {
                var owner = property.ContainingType.ToDisplayString(TypeFormat);

                return ValueForms(property.Type.ToDisplayString(TypeFormat))
                    .Select(
                        (form, index) =>
                            (
                                ModifierShape.ForProperty(
                                    property.Name,
                                    form,
                                    owner,
                                    isPlainValue: index == 0
                                ),
                                $"{property.Name}({form})"
                            )
                    );
            });

    /// <summary>
    /// A value, a reactive value (a signal or a computed, through the covariant <c>IReadable&lt;T&gt;</c>) or a
    /// reader: what each property modifier accepts; the value first.
    /// </summary>
    private static IEnumerable<string> ValueForms(string type) =>
        [type, $"{RuntimeNames.ReactiveReadable}<{type}>", $"global::System.Func<{type}>"];

    private static IEnumerable<(ModifierShape Shape, string Signature)> EventModifiers(
        ITypeSymbol element,
        IEnumerable<IMethodSymbol> events
    ) =>
        events
            .Where(extension => Accepts(extension.Parameters[0].Type, element))
            .Select(extension =>
            {
                var parameters = extension.Parameters.Skip(1).ToList();

                var types = parameters.Select(parameter =>
                    parameter.Type.ToDisplayString(TypeFormat)
                );

                var shape = ModifierShape.ForEvent(
                    extension.Name,
                    string.Join(
                        ", ",
                        parameters.Select(parameter => parameter.ToDisplayString(ParameterFormat))
                    ),
                    $"{extension.ContainingType.ToDisplayString(TypeFormat)}.{extension.Name}",
                    $"{extension.ContainingType.Name}.{extension.Name}"
                );

                return (shape, $"{extension.Name}({string.Join(",", types)})");
            });

    private static bool IsBuilderFactory(IMethodSymbol method) =>
        method
            is {
                IsStatic: true,
                ReturnsVoid: true,
                DeclaredAccessibility: Accessibility.Public,
                Parameters.Length: 1
            }
        && MetanuiSymbols.IsBuilder(method.Parameters[0].Type);

    private static ITypeSymbol ElementType(IMethodSymbol builder) =>
        ((INamedTypeSymbol)builder.Parameters[0].Type).TypeArguments[0];

    private static string NodeName(ITypeSymbol element) => $"{element.Name}Node";

    /// <summary>The settable properties of the element and its bases (no indexer, static or init-only); a redeclared one appears once.</summary>
    private static IEnumerable<IPropertySymbol> SettableProperties(ITypeSymbol element) =>
        new[] { element }
            .Concat(element.AllInterfaces)
            .Concat(BaseClasses(element))
            .SelectMany(type => type.GetMembers().OfType<IPropertySymbol>())
            .Where(IsModifiable)
            .GroupBy(property => property.Name)
            .Select(group => group.First());

    private static bool IsModifiable(IPropertySymbol property) =>
        property
            is {
                IsStatic: false,
                IsIndexer: false,
                SetMethod: { DeclaredAccessibility: Accessibility.Public, IsInitOnly: false }
            };

    private static IEnumerable<ITypeSymbol> BaseClasses(ITypeSymbol type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            yield return current;
        }
    }

    private static List<IMethodSymbol> EventExtensions(INamespaceSymbol ns) =>
        [
            .. ns.GetTypeMembers()
                .Where(type => type.IsStatic)
                .SelectMany(type => type.GetMembers().OfType<IMethodSymbol>())
                .Where(IsEventExtension),
        ];

    private static bool IsEventExtension(IMethodSymbol method) =>
        method
            is {
                IsExtensionMethod: true,
                IsGenericMethod: false,
                ReturnsVoid: true,
                DeclaredAccessibility: Accessibility.Public
            };

    private static bool Accepts(ITypeSymbol parameter, ITypeSymbol element) =>
        SymbolEqualityComparer.Default.Equals(parameter, element)
        || element.AllInterfaces.Contains(parameter, SymbolEqualityComparer.Default)
        || BaseClasses(element).Contains(parameter, SymbolEqualityComparer.Default);
}
