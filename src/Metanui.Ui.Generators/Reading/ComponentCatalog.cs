using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Metanui.Ui.Generators.Reading;

/// <summary>The components a render can call as functions, found in the compilation.</summary>
internal sealed class ComponentCatalog(IReadOnlyDictionary<string, ComponentShape> components)
{
    public IEnumerable<ComponentShape> All => components.Values;

    public ComponentShape? Find(string name) =>
        components.TryGetValue(name, out var shape) ? shape : null;

    public static ComponentCatalog From(Compilation compilation)
    {
        var shapes = new Dictionary<string, ComponentShape>();

        foreach (var type in AllTypes(compilation.Assembly.GlobalNamespace).Where(IsComponent))
        {
            shapes[type.Name] = ComponentShape.From(type);
        }

        return new ComponentCatalog(shapes);
    }

    public static bool IsComponent(INamedTypeSymbol type) =>
        !type.IsAbstract && BaseComponent(type) is not null;

    private static INamedTypeSymbol? BaseComponent(INamedTypeSymbol type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (
                current is { Name: "Component", Arity: 1 }
                && current.ContainingNamespace.ToDisplayString() == "Metanui.Ui"
            )
            {
                return current;
            }
        }

        return null;
    }

    private static IEnumerable<INamedTypeSymbol> AllTypes(INamespaceSymbol root) =>
        root.GetTypeMembers().Concat(root.GetNamespaceMembers().SelectMany(AllTypes));
}

/// <summary>A component's name and the settable properties a call can bind.</summary>
internal sealed class ComponentShape(
    string name,
    string fullName,
    IReadOnlyList<ComponentProperty> properties
)
{
    public string Name { get; } = name;

    public string FullName { get; } = fullName;

    public IReadOnlyList<ComponentProperty> Properties { get; } = properties;

    public ComponentProperty? FindProperty(string parameter) =>
        Properties.FirstOrDefault(property => property.Parameter == parameter);

    public static ComponentShape From(INamedTypeSymbol type)
    {
        var properties = new List<ComponentProperty>();

        for (var current = type; current is not null; current = current.BaseType)
        {
            properties.AddRange(
                current
                    .GetMembers()
                    .OfType<IPropertySymbol>()
                    .Where(property =>
                        property
                            is {
                                DeclaredAccessibility: Accessibility.Public,
                                SetMethod: not null,
                                IsStatic: false
                            }
                    )
                    .Select(ComponentProperty.From)
            );
        }

        return new ComponentShape(
            type.Name,
            type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            properties
        );
    }
}

/// <summary>A settable component property and how a call names and types it.</summary>
internal sealed class ComponentProperty(string name, bool isProp, string parameterType)
{
    public string Name { get; } = name;

    /// <summary>The camel-case parameter name of the call: <c>Label</c> is <c>label</c>.</summary>
    public string Parameter { get; } = char.ToLowerInvariant(name[0]) + name.Substring(1);

    public bool IsProp { get; } = isProp;

    /// <summary>The stub parameter type: <c>T</c> for a <c>Prop&lt;T&gt;</c>, the property type otherwise.</summary>
    public string ParameterType { get; } = parameterType;

    public static ComponentProperty From(IPropertySymbol property)
    {
        var isProp =
            property.Type is INamedTypeSymbol { Name: "Prop", Arity: 1 } prop
            && prop.ContainingNamespace.ToDisplayString() == "Metanui.Ui";
        var type = isProp ? ((INamedTypeSymbol)property.Type).TypeArguments[0] : property.Type;

        return new ComponentProperty(
            property.Name,
            isProp,
            type.ToDisplayString(
                SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
                    SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier
                        | SymbolDisplayMiscellaneousOptions.UseSpecialTypes
                )
            )
        );
    }
}
