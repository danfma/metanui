using System.Collections.Generic;
using System.Linq;

namespace Metanui.Ui.Generators.Razor;

/// <summary>One piece of a parsed <c>.razor</c> body (the supported subset).</summary>
internal abstract class RazorNode { }

/// <summary>Text and <c>@expressions</c> run together: <c>In list: @count.Value</c>.</summary>
internal sealed class RazorText(IReadOnlyList<RazorSegment> segments) : RazorNode
{
    public IReadOnlyList<RazorSegment> Segments { get; } = segments;
}

/// <summary>A literal piece of text, or a C# expression (<c>@x</c>, <c>@(x)</c>).</summary>
internal sealed class RazorSegment(string text, bool isExpression)
{
    public string Text { get; } = text;

    public bool IsExpression { get; } = isExpression;
}

/// <summary>An element (<c>&lt;section&gt;</c>) or a component (<c>&lt;Counter /&gt;</c>), with attributes and children.</summary>
internal sealed class RazorElement(
    string tag,
    IReadOnlyList<RazorAttribute> attributes,
    IReadOnlyList<RazorNode> children,
    int line
) : RazorNode
{
    public string Tag { get; } = tag;

    public IReadOnlyList<RazorAttribute> Attributes { get; } = attributes;

    public IReadOnlyList<RazorNode> Children { get; } = children;

    public int Line { get; } = line;

    /// <summary>A PascalCase tag names a component.</summary>
    public bool IsComponent => Tag.Length > 0 && char.IsUpper(Tag[0]);
}

/// <summary>An attribute: its name (<c>class</c>, <c>@onclick</c>, <c>Label</c>) and its value as written.</summary>
internal sealed class RazorAttribute(
    string name,
    string rawValue,
    IReadOnlyList<RazorSegment> segments
)
{
    public string Name { get; } = name;

    /// <summary>The value between the quotes, as written (C# code for a directive or a non-string parameter).</summary>
    public string RawValue { get; } = rawValue;

    /// <summary>The value as text and <c>@expressions</c>.</summary>
    public IReadOnlyList<RazorSegment> Segments { get; } = segments;
}

/// <summary>A C# statement copied as written (<c>var label = ...;</c>, or the content of <c>@{ ... }</c>).</summary>
internal sealed class RazorStatement(string code) : RazorNode
{
    public string Code { get; } = code;
}

/// <summary><c>@if (c) { ... } else if ... else { ... }</c>.</summary>
internal sealed class RazorIf(
    string condition,
    IReadOnlyList<RazorNode> then,
    IReadOnlyList<RazorNode>? otherwise
) : RazorNode
{
    public string Condition { get; } = condition;

    public IReadOnlyList<RazorNode> Then { get; } = then;

    /// <summary>The else branch: its nodes, or a single nested <see cref="RazorIf" /> for <c>else if</c>.</summary>
    public IReadOnlyList<RazorNode>? Otherwise { get; } = otherwise;
}

/// <summary><c>@foreach (var x in source) { ... }</c>.</summary>
internal sealed class RazorForEach(string header, IReadOnlyList<RazorNode> body) : RazorNode
{
    /// <summary>What is between the parentheses: <c>var x in source</c>.</summary>
    public string Header { get; } = header;

    public IReadOnlyList<RazorNode> Body { get; } = body;
}

/// <summary>A parsed <c>.razor</c> file.</summary>
internal sealed class RazorDocument(
    IReadOnlyList<string> usings,
    string? ns,
    IReadOnlyList<RazorNode> body,
    string code,
    IReadOnlyList<string> unsupported
)
{
    public IReadOnlyList<string> Usings { get; } = usings;

    /// <summary>The <c>@namespace</c>, if any.</summary>
    public string? Namespace { get; } = ns;

    public IReadOnlyList<RazorNode> Body { get; } = body;

    /// <summary>The content of the <c>@code</c> blocks: the component's members.</summary>
    public string Code { get; } = code;

    /// <summary>What the subset does not support, to report.</summary>
    public IReadOnlyList<string> Unsupported { get; } = unsupported;

    /// <summary>
    /// This document with <paramref name="imports" /> added to its usings (from <c>_Imports.razor</c>), minus the
    /// ASP.NET namespaces, which are there for the editor only.
    /// </summary>
    public RazorDocument WithUsings(IReadOnlyList<string> imports) =>
        new(
            [
                .. imports
                    .Concat(Usings)
                    .Where(directive => !directive.StartsWith("Microsoft.AspNetCore"))
                    .Distinct(),
            ],
            Namespace,
            Body,
            Code,
            Unsupported
        );
}
