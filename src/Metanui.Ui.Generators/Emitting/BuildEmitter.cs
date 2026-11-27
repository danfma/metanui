using System.Collections.Generic;
using System.Text;
using Metanui.Ui.Generators.Ir;

namespace Metanui.Ui.Generators.Emitting;

/// <summary>
/// The back-end for the current runtime API: emits a <c>Build</c> body with builder lambdas,
/// <c>Bind</c>, <c>Text</c>, <c>For</c>, <c>Show</c> and <c>Create</c>. Only dynamic expressions get a
/// binding; static ones are written once.
/// </summary>
internal sealed class BuildEmitter
{
    private readonly StringBuilder _output = new();

    private int _depth;

    private int _nextName;

    public static string Emit(IReadOnlyList<RenderNode> nodes, int depth)
    {
        var emitter = new BuildEmitter { _depth = depth };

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
