using System;
using System.Collections.Generic;
using System.Text;
using Metanui.Ui.Generators.Ir;

namespace Metanui.Ui.Generators.Emitting;

/// <summary>
/// The back-end: emits a <c>Build</c> body over the runtime API (element factories taking a builder
/// lambda, plus <c>View</c>'s <c>Bind</c>, <c>Text</c>, <c>Live</c>, <c>For</c> and <c>Show</c>). Only
/// dynamic expressions get a binding; static ones are written once.
/// </summary>
/// <remarks>
/// <c>View</c> members are called fully qualified, so a member of the component with the same name
/// (a <c>Show</c> method, a <c>Text</c> helper) cannot capture them.
/// </remarks>
internal sealed class BuildEmitter
{
    private const string View = RuntimeNames.View;

    private readonly StringBuilder _output = new();

    private int _depth;

    /// <summary>
    /// Names the builder-lambda parameters the generator introduces. The double underscore keeps them
    /// clear of user names; the counter makes them unique within one <c>Build</c>.
    /// </summary>
    private int _nextName;

    private BuildEmitter(int depth) => _depth = depth;

    public static string Emit(IReadOnlyList<RenderNode> nodes, int depth)
    {
        var emitter = new BuildEmitter(depth);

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
                Verbatim(verbatim.Code);
                break;
            case BoundCallNode call:
                Line($"{View}.Bind(() => {call.Code});");
                break;
            case SequenceNode sequence:
                EmitAll(sequence.Nodes);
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
                EmitForEach(loop);
                break;
            case IfNode branch when branch.Condition.IsDynamic:
                EmitShow(branch);
                break;
            case IfNode branch:
                EmitPlainIf(branch);
                break;
            case ComponentNode component:
                EmitComponent(component);
                break;
            default:
                throw new InvalidOperationException($"No emission for {node.GetType().Name}.");
        }
    }

    private void EmitForEach(ForEachNode loop)
    {
        var key = loop.Key is null ? "" : $"{loop.Key}, ";

        Block($"{View}.For(() => {loop.Source.Code}, {key}{loop.Item} =>", loop.Body, "});");
    }

    private void EmitPlainIf(IfNode branch)
    {
        Block($"if ({branch.Condition.Code})", branch.Then, "}");

        if (branch.Otherwise is not null)
        {
            Block("else", branch.Otherwise, "}");
        }
    }

    private void EmitShow(IfNode branch)
    {
        var head = $"{View}.Show(() => {branch.Condition.Code}, () =>";

        if (branch.Otherwise is null)
        {
            Block(head, branch.Then, "});");

            return;
        }

        Block(head, branch.Then, "},");
        Block("() =>", branch.Otherwise, "});");
    }

    private void EmitComponent(ComponentNode component)
    {
        if (component.Arguments.Count == 0)
        {
            Line($"{component.Type}.Create();");

            return;
        }

        var variable = FreshName();

        Line($"{component.Type}.Create({variable} =>");
        Line("{");

        Nested(() =>
        {
            foreach (var argument in component.Arguments)
            {
                EmitArgument(variable, argument);
            }
        });

        Line("});");
    }

    private void EmitArgument(string component, ComponentArgument argument)
    {
        if (argument.Body is null)
        {
            Line($"{component}.{argument.Property} = {PropValue(argument)};");

            return;
        }

        Block($"{component}.{argument.Property} = () =>", argument.Body, "};");
    }

    private void Block(string head, IReadOnlyList<RenderNode> body, string close)
    {
        Line(head);
        Line("{");
        Nested(() => EmitAll(body));
        Line(close);
    }

    private void Nested(Action body)
    {
        _depth++;
        body();
        _depth--;
    }

    private string FreshName() => $"__node{_nextName++}";

    private void Line(string code) => _output.Append(' ', _depth * 4).Append(code).Append('\n');

    /// <summary>
    /// Copied code is indented on its first line only: re-indenting the rest would change a multi-line
    /// verbatim string.
    /// </summary>
    private void Verbatim(string code) => Line(code.Trim());

    private static string PropValue(ComponentArgument argument) =>
        argument.IsProp && argument.Value.IsDynamic
            ? $"{View}.Live(() => {argument.Value.Code})"
            : argument.Value.Code;

    private static string Assignment(AssignNode assign) =>
        assign.Value.IsDynamic
            ? $"{View}.Bind(() => {assign.Target} = {assign.Value.Code});"
            : $"{assign.Target} = {assign.Value.Code};";

    private static string TextCall(RenderExpression text) =>
        text.IsDynamic ? $"{View}.Text(() => {text.Code})" : $"{View}.Text({text.Code})";
}
