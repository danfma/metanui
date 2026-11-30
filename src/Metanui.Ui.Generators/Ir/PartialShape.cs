using System.Collections.Generic;

namespace Metanui.Ui.Generators.Ir;

/// <summary>
/// Where the generated partial goes and what surrounds <c>Build</c> in it: the scopes of the
/// component's declaration (file usings, namespaces with their own usings, containing types) and the
/// stubs its <c>Render</c> calls need.
/// </summary>
internal sealed class PartialShape(
    IReadOnlyList<string> fileUsings,
    IReadOnlyList<NamespaceScope> namespaces,
    IReadOnlyList<string> containers,
    string type,
    IReadOnlyList<ComponentStub> stubs
)
{
    /// <summary>The <c>using</c> directives of the file, outside any namespace (not the global ones).</summary>
    public IReadOnlyList<string> FileUsings { get; } = fileUsings;

    /// <summary>The enclosing namespaces, outermost first, each with the usings declared in it.</summary>
    public IReadOnlyList<NamespaceScope> Namespaces { get; } = namespaces;

    /// <summary>The partial headers of the containing types, outermost first (<c>partial class Outer&lt;T&gt;</c>).</summary>
    public IReadOnlyList<string> Containers { get; } = containers;

    /// <summary>The component's own partial header (<c>partial class Counter</c>).</summary>
    public string Type { get; } = type;

    public IReadOnlyList<ComponentStub> Stubs { get; } = stubs;
}

/// <summary>A namespace the component is declared in, and the usings declared inside it.</summary>
internal sealed class NamespaceScope(string name, IReadOnlyList<string> usings)
{
    public string Name { get; } = name;

    public IReadOnlyList<string> Usings { get; } = usings;
}

/// <summary>
/// A never-called method named like a component, so that calling the component as a function in
/// <c>Render</c> compiles; one parameter per settable property.
/// </summary>
internal sealed class ComponentStub(string name, IReadOnlyList<StubParameter> parameters)
{
    public string Name { get; } = name;

    public IReadOnlyList<StubParameter> Parameters { get; } = parameters;
}

/// <summary>A stub parameter: its type and its (escaped) name.</summary>
internal sealed class StubParameter(string type, string name)
{
    public string Type { get; } = type;

    public string Name { get; } = name;
}
