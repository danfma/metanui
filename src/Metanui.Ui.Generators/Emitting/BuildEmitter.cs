using System.Collections.Generic;
using System.Text;
using Metanui.Ui.Generators.Ir;

namespace Metanui.Ui.Generators.Emitting;

/// <summary>
/// The back-end: emits a <c>Build</c> body over the runtime API. Only dynamic expressions get a
/// binding; static ones are written once.
/// </summary>
/// <remarks>
/// Two styles, to compare. <see cref="BuildStyle.Builder" /> keeps the builder lambdas
/// (<c>Div(d =&gt; { ... })</c>). <see cref="BuildStyle.Flat" /> creates each element detached, fills
/// it and appends it, as Solid's compiler does, so a static subtree allocates no closure; a region or
/// a component inside a flat element runs through <c>Builder.Into(parent, ...)</c>.
/// </remarks>
internal sealed class BuildEmitter
{
    private const string BuilderType = "global::Metanui.Ui.Building.Builder";

    private readonly StringBuilder _output = new();

    private BuildStyle _style;

    private int _depth;

    private int _nextName;

    /// <summary>The flat element being filled, or null at the ambient insertion point.</summary>
    private string? _parent;

    public static string Emit(IReadOnlyList<RenderNode> nodes, int depth, BuildStyle style)
    {
        var emitter = new BuildEmitter { _depth = depth, _style = style };

        emitter.EmitAll(nodes);

        return emitter._output.ToString();
    }

    private void EmitAll(IReadOnlyList<RenderNode> nodes)
    {
        foreach (var node in nodes)
        {
            EmitNode(node);
        }
    }

    private void EmitNode(RenderNode node)
    {
        if (_style == BuildStyle.Flat && EmitFlat(node))
        {
            return;
        }

        switch (node)
        {
            case VerbatimNode verbatim:
                Line(verbatim.Code.Trim());
                break;
            case ElementNode element:
                Block($"{element.Factory}({element.Variable} =>", element.Body, "});");
                break;
            case TextElementNode text:
                Line($"{text.Factory}({FreshName()} => {TextCall(text.Text)});");
                break;
            case TextNode text:
                Line(TextCall(text.Text) + ";");
                break;
            case AssignNode assign:
                Line(Assignment(assign));
                break;
            case ForEachNode loop:
                Block($"For(() => {loop.Source.Code}, {loop.Item} =>", loop.Body, "});");
                break;
            case IfNode branch:
                EmitIf(branch);
                break;
            case ComponentNode component:
                EmitComponent(component);
                break;
        }
    }

    private bool EmitFlat(RenderNode node)
    {
        switch (node)
        {
            case ElementNode { Shape: { } shape } element:
                EmitFlatElement(element.Variable, shape, () => EmitAll(element.Body));
                return true;
            case TextElementNode { Shape: { } shape } text:
                var variable = FreshName();

                EmitFlatElement(variable, shape, () => Line($"TextIn({variable}, {TextValue(text.Text)});"));
                return true;
            case TextNode text when _parent is not null:
                Line($"TextIn({_parent}, {TextValue(text.Text)});");
                return true;
            case ForEachNode or ComponentNode or IfNode { Condition.IsDynamic: true } when _parent is not null:
                EmitInto(node);
                return true;
            default:
                return false;
        }
    }

    private void EmitFlatElement(string variable, ElementShape shape, System.Action body)
    {
        var parent = _parent;

        Line("{");
        _depth++;
        Line($"var {variable} = {shape.Owner}.New<{shape.ElementType}>(\"{shape.Tag}\");");
        _parent = variable;
        body();
        _parent = parent;
        Line(parent is null ? $"{BuilderType}.Add({variable});" : $"{BuilderType}.Append({parent}, {variable});");
        _depth--;
        Line("}");
    }

    private void EmitInto(RenderNode region)
    {
        var parent = _parent;

        Line($"{BuilderType}.Into({parent}, () =>");
        Line("{");
        _depth++;
        _parent = null;
        EmitNode(region);
        _parent = parent;
        _depth--;
        Line("});");
    }

    private static string TextValue(RenderExpression text) =>
        text.IsDynamic ? $"() => {text.Code}" : text.Code;

    private void EmitIf(IfNode branch)
    {
        if (!branch.Condition.IsDynamic)
        {
            Block($"if ({branch.Condition.Code})", branch.Then, "}", lambda: false);

            if (branch.Otherwise is not null)
            {
                Block("else", branch.Otherwise, "}", lambda: false);
            }

            return;
        }

        if (branch.Otherwise is null)
        {
            Block($"Show(() => {branch.Condition.Code}, () =>", branch.Then, "});");

            return;
        }

        Block($"Show(() => {branch.Condition.Code}, () =>", branch.Then, "},");
        _depth++;
        Block("() =>", branch.Otherwise, "});");
        _depth--;
    }

    private void EmitComponent(ComponentNode component)
    {
        var variable = FreshName();

        if (component.Arguments.Count == 0)
        {
            Line($"{component.Type}.Create();");

            return;
        }

        Line($"{component.Type}.Create({variable} =>");
        Line("{");
        _depth++;

        foreach (var argument in component.Arguments)
        {
            Line($"{variable}.{argument.Property} = {PropValue(argument)};");
        }

        _depth--;
        Line("});");
    }

    private static string PropValue(ComponentArgument argument) =>
        argument.IsProp && argument.Value.IsDynamic
            ? $"Live(() => {argument.Value.Code})"
            : argument.Value.Code;

    private static string Assignment(AssignNode assign) =>
        assign.Value.IsDynamic
            ? $"Bind(() => {assign.Target} = {assign.Value.Code});"
            : $"{assign.Target} = {assign.Value.Code};";

    private static string TextCall(RenderExpression text) =>
        text.IsDynamic ? $"Text(() => {text.Code})" : $"Text({text.Code})";

    private void Block(
        string head,
        IReadOnlyList<RenderNode> body,
        string close,
        bool lambda = true
    )
    {
        Line(head);
        Line("{");
        _depth++;
        EmitAll(body);
        _depth--;
        Line(lambda ? close : "}");
    }

    private string FreshName() => $"__node{_nextName++}";

    private void Line(string code)
    {
        foreach (var line in code.Split('\n'))
        {
            _output.Append(' ', _depth * 4).Append(line.TrimEnd('\r')).Append('\n');
        }
    }
}
