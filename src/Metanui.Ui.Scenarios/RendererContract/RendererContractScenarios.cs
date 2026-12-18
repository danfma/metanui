using Metanui.Reactive.Scenarios;

namespace Metanui.Ui.Scenarios.RendererContract;

/// <summary>
/// Platform-agnostic contract scenarios runnable against any <see cref="IWidgetRenderer" />.
/// </summary>
public static class RendererContractScenarios
{
    public static Scenario[] For(
        string platform,
        Func<IWidgetRenderer> createRenderer,
        IWidgetRendererProbe probe
    ) =>
        [
            new($"{platform} renderer: an anchor is a placeholder child", expect =>
                AnAnchorIsAPlaceholderChild(expect, createRenderer(), probe)
            ),
            new($"{platform} renderer: a null anchor appends", expect =>
                ANullAnchorAppends(expect, createRenderer(), probe)
            ),
            new($"{platform} renderer: insert goes before the anchor", expect =>
                InsertGoesBeforeTheAnchor(expect, createRenderer(), probe)
            ),
            new($"{platform} renderer: an existing child is moved before the anchor", expect =>
                AnExistingChildIsMovedBeforeTheAnchor(expect, createRenderer(), probe)
            ),
            new($"{platform} renderer: an existing child is moved last by a null anchor", expect =>
                AnExistingChildIsMovedLastByANullAnchor(expect, createRenderer(), probe)
            ),
            new($"{platform} renderer: remove takes the child out", expect =>
                RemoveTakesTheChildOut(expect, createRenderer(), probe)
            ),
            new($"{platform} renderer: label is created and text is updated", expect =>
                LabelIsCreatedAndTextIsUpdated(expect, createRenderer(), probe)
            ),
            new(
                $"{platform} renderer: button updates text, disabled state, and invokes click",
                expect =>
                    ButtonUpdatesTextDisabledStateAndInvokesClick(expect, createRenderer(), probe)
            ),
            new(
                $"{platform} renderer: text input updates value, disabled state, and notifies input",
                expect =>
                    TextInputUpdatesValueDisabledStateAndNotifiesInput(
                        expect,
                        createRenderer(),
                        probe
                    )
            ),
            new(
                $"{platform} renderer: checkbox updates checked state and notifies change",
                expect =>
                    CheckboxUpdatesCheckedStateAndNotifiesChange(expect, createRenderer(), probe)
            ),
            new($"{platform} renderer: set visible hides and restores element", expect =>
                SetVisibleHidesAndRestoresElement(expect, createRenderer(), probe)
            ),
        ];

    private static void AnAnchorIsAPlaceholderChild(
        IExpect expect,
        IWidgetRenderer renderer,
        IWidgetRendererProbe probe
    )
    {
        var parent = probe.CreateParent();
        var anchor = renderer.CreateAnchor();

        renderer.Insert(parent, anchor, null);

        expect.IsTrue(probe.IsAnchor(anchor), "is anchor");
        expect.IsTrue(!probe.IsAnchor(renderer.CreateLabel("a", 0, false)), "label is not anchor");
        expect.Equal("^", Print(probe, parent), "children");
    }

    private static void ANullAnchorAppends(
        IExpect expect,
        IWidgetRenderer renderer,
        IWidgetRendererProbe probe
    )
    {
        var parent = ParentWith(renderer, probe, "a", "b");

        renderer.Insert(parent, renderer.CreateLabel("c", 0, false), null);

        expect.Equal("a b c", Print(probe, parent), "children");
    }

    private static void InsertGoesBeforeTheAnchor(
        IExpect expect,
        IWidgetRenderer renderer,
        IWidgetRendererProbe probe
    )
    {
        var parent = probe.CreateParent();
        var anchor = renderer.CreateAnchor();

        renderer.Insert(parent, anchor, null);
        renderer.Insert(parent, renderer.CreateLabel("a", 0, false), anchor);
        renderer.Insert(parent, renderer.CreateLabel("b", 0, false), anchor);

        expect.Equal("a b ^", Print(probe, parent), "children");
    }

    private static void AnExistingChildIsMovedBeforeTheAnchor(
        IExpect expect,
        IWidgetRenderer renderer,
        IWidgetRendererProbe probe
    )
    {
        var parent = ParentWith(renderer, probe, "a", "b", "c");

        renderer.Insert(parent, probe.ChildAt(parent, 2), probe.ChildAt(parent, 0));

        expect.Equal("c a b", Print(probe, parent), "children");
    }

    private static void AnExistingChildIsMovedLastByANullAnchor(
        IExpect expect,
        IWidgetRenderer renderer,
        IWidgetRendererProbe probe
    )
    {
        var parent = ParentWith(renderer, probe, "a", "b", "c");

        renderer.Insert(parent, probe.ChildAt(parent, 0), null);

        expect.Equal("b c a", Print(probe, parent), "children");
    }

    private static void RemoveTakesTheChildOut(
        IExpect expect,
        IWidgetRenderer renderer,
        IWidgetRendererProbe probe
    )
    {
        var parent = ParentWith(renderer, probe, "a", "b", "c");

        renderer.Remove(parent, probe.ChildAt(parent, 1));

        expect.Equal("a c", Print(probe, parent), "children");
    }

    private static void LabelIsCreatedAndTextIsUpdated(
        IExpect expect,
        IWidgetRenderer renderer,
        IWidgetRendererProbe probe
    )
    {
        var label = renderer.CreateLabel("a", 0, false);

        expect.Equal("a", probe.LabelText(label), "created");

        renderer.SetLabelText(label, "b");

        expect.Equal("b", probe.LabelText(label), "updated");
    }

    private static void ButtonUpdatesTextDisabledStateAndInvokesClick(
        IExpect expect,
        IWidgetRenderer renderer,
        IWidgetRendererProbe probe
    )
    {
        var clicks = 0;
        var button = renderer.CreateButton("go", false);

        renderer.OnButtonClick(button, () => clicks++);

        expect.Equal("go", probe.ButtonText(button), "initial text");
        expect.IsTrue(!probe.ButtonDisabled(button), "initially enabled");

        probe.TriggerClick(button);
        renderer.SetButtonText(button, "save");
        renderer.SetButtonDisabled(button, true);

        expect.Equal(1, clicks, "click handler invoked");
        expect.Equal("save", probe.ButtonText(button), "updated text");
        expect.IsTrue(probe.ButtonDisabled(button), "disabled");
    }

    private static void TextInputUpdatesValueDisabledStateAndNotifiesInput(
        IExpect expect,
        IWidgetRenderer renderer,
        IWidgetRendererProbe probe
    )
    {
        var seen = "";
        var input = renderer.CreateTextInput("name", "a", false);

        renderer.OnTextInput(input, value => seen = value);

        expect.Equal("a", probe.InputValue(input), "initial value");
        expect.IsTrue(!probe.InputDisabled(input), "initially enabled");

        probe.TriggerInput(input, "typed");

        expect.Equal("typed", seen, "input handler invoked");

        renderer.SetTextInputValue(input, "b");
        renderer.SetTextInputDisabled(input, true);

        expect.Equal("b", probe.InputValue(input), "updated value");
        expect.IsTrue(probe.InputDisabled(input), "disabled");
    }

    private static void CheckboxUpdatesCheckedStateAndNotifiesChange(
        IExpect expect,
        IWidgetRenderer renderer,
        IWidgetRendererProbe probe
    )
    {
        var seen = false;
        var checkbox = renderer.CreateCheckbox("flag", false);

        renderer.OnCheckboxChanged(checkbox, value => seen = value);

        expect.IsTrue(!probe.CheckboxChecked(checkbox), "initially unchecked");

        probe.TriggerCheckbox(checkbox, true);

        expect.IsTrue(seen, "change handler invoked");

        renderer.SetCheckboxChecked(checkbox, false);

        expect.IsTrue(!probe.CheckboxChecked(checkbox), "updated checked");
    }

    private static void SetVisibleHidesAndRestoresElement(
        IExpect expect,
        IWidgetRenderer renderer,
        IWidgetRendererProbe probe
    )
    {
        var stack = renderer.CreateStack(vertical: true, spacing: 0);

        expect.IsTrue(probe.IsVisible(stack), "visible by default");

        renderer.SetVisible(stack, false);

        expect.IsTrue(!probe.IsVisible(stack), "hidden");

        renderer.SetVisible(stack, true);

        expect.IsTrue(probe.IsVisible(stack), "restored");
    }

    private static object ParentWith(
        IWidgetRenderer renderer,
        IWidgetRendererProbe probe,
        params string[] labels
    )
    {
        var parent = probe.CreateParent();

        foreach (var text in labels)
        {
            renderer.Insert(parent, renderer.CreateLabel(text, 0, false), null);
        }

        return parent;
    }

    private static string Print(IWidgetRendererProbe probe, object parent)
    {
        var printed = "";

        for (var index = 0; index < probe.ChildCount(parent); index++)
        {
            var child = probe.ChildAt(parent, index);
            var part = probe.IsAnchor(child) ? "^" : probe.LabelText(child);

            printed = printed.Length == 0 ? part : $"{printed} {part}";
        }

        return printed;
    }
}
