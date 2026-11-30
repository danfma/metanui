using System.Collections.Generic;
using System.Linq;
using Metanui.Ui.Generators.Ir;
using Metanui.Ui.Generators.Symbols;
using Microsoft.CodeAnalysis;

namespace Metanui.Ui.Generators.Reading;

/// <summary>A component that a <c>Render</c> calls as a function, and the properties a call can set.</summary>
internal sealed class ComponentShape(
    string name,
    string fullName,
    bool isGeneric,
    IReadOnlyList<ComponentProperty> properties
)
{
    public string Name { get; } = name;

    /// <summary>The fully qualified name (<c>global::...</c>), so a stub named like it does not capture it.</summary>
    public string FullName { get; } = fullName;

    /// <summary>A generic component cannot be called as a function yet: its type arguments are unknown.</summary>
    public bool IsGeneric { get; } = isGeneric;

    public IReadOnlyList<ComponentProperty> Properties { get; } = properties;

    /// <summary>The property a call argument names (<c>label:</c> names <c>Label</c>), if any.</summary>
    public ComponentProperty? FindProperty(string parameter) =>
        Properties.FirstOrDefault(property => property.Parameter == parameter);

    public ComponentStub ToStub() =>
        new(
            Name,
            [
                .. Properties.Select(property => new StubParameter(
                    property.ParameterType,
                    property.ParameterIdentifier
                )),
            ]
        );

    /// <summary>
    /// The component <paramref name="name" /> names at <paramref name="position" />, if any. A
    /// component call cannot bind during generation (its stub is generator output), so the name is
    /// looked up as a type.
    /// </summary>
    public static ComponentShape? Find(SemanticModel model, int position, string name) =>
        model
            .LookupNamespacesAndTypes(position, name: name)
            .OfType<INamedTypeSymbol>()
            .Where(MetanuiSymbols.IsComponent)
            .Select(From)
            .FirstOrDefault();

    private static ComponentShape From(INamedTypeSymbol type) =>
        new(
            type.Name,
            type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            type.IsGenericType,
            SettableProperties(type)
        );

    /// <summary>The public settable properties, most derived first; an overridden one appears once.</summary>
    private static List<ComponentProperty> SettableProperties(INamedTypeSymbol type)
    {
        var properties = new List<ComponentProperty>();
        var seen = new HashSet<string>();

        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (
                var property in current.GetMembers().OfType<IPropertySymbol>().Where(IsSettable)
            )
            {
                if (seen.Add(property.Name))
                {
                    properties.Add(ComponentProperty.From(property));
                }
            }
        }

        return properties;
    }

    private static bool IsSettable(IPropertySymbol property) =>
        property
            is {
                DeclaredAccessibility: Accessibility.Public,
                SetMethod: not null,
                IsStatic: false
            };
}
