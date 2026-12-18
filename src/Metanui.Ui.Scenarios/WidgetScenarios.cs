using Metanui.Reactive;
using Metanui.Reactive.Scenarios;
using Metanui.Ui.Scenarios.Fakes;
using static Metanui.Ui.Flow;

namespace Metanui.Ui.Scenarios;

/// <summary>Scenarios for built-in widgets, modifiers, two-way bindings, and mount hooks.</summary>
public static class WidgetScenarios
{
    public static Scenario[] All { get; } =
    [
        new Scenario("static widget tree is mounted in order", StaticWidgetTreeIsMountedInOrder),
        new Scenario(
            "layout modifiers apply when set and skip untouched widgets",
            LayoutModifiersApplyWhenSetAndSkipUntouchedWidgets
        ),
        new Scenario(
            "visibility modifier supports static and reactive values",
            VisibilityModifierSupportsStaticAndReactiveValues
        ),
        new Scenario(
            "button binds text, disabled state, and handles clicks",
            ButtonBindsTextDisabledStateAndHandlesClicks
        ),
        new Scenario(
            "text input supports one-way and two-way bindings",
            TextInputSupportsOneWayAndTwoWayBindings
        ),
        new Scenario(
            "checkbox supports one-way and two-way bindings",
            CheckboxSupportsOneWayAndTwoWayBindings
        ),
        new Scenario("mount hooks run in registration order", MountHooksRunInRegistrationOrder),
    ];

    private static void StaticWidgetTreeIsMountedInOrder(IExpect expect)
    {
        var host = new FakeHost();

        host.Mount(
            new VStack(spacing: 8).Children(
                new HStack(spacing: 4).Children(new Label("a"), Empty(), new Label("b")),
                new Border().BorderWidth(1).CornerRadius(6).Child(new Label("boxed")),
                new Grid(rows: "Auto", columns: "*, Auto", spacing: 6).Children(
                    new Label("cell0").Row(0).Column(0),
                    new Label("cell1").Row(0).Column(1)
                ),
                Group(new Label("grouped1"), new Label("grouped2"))
            )
        );

        expect.Equal(
            "vstack(hstack(label\"a\" label\"b\") border(label\"boxed\") grid(label\"cell0\" label\"cell1\") label\"grouped1\" label\"grouped2\")",
            host.Print(),
            "tree"
        );
    }

    private static void LayoutModifiersApplyWhenSetAndSkipUntouchedWidgets(IExpect expect)
    {
        var host = new FakeHost();

        host.Mount(
            new VStack().Children(
                new Label("plain"),
                new Label("styled")
                    .Padding(8, 12)
                    .Margin(4)
                    .Width(100)
                    .Height(40)
                    .Fill()
                    .Background("#111")
                    .Foreground("#fff")
                    .AlignCenter()
                    .Row(1)
                    .Column(2)
                    .RowSpan(2)
                    .ColumnSpan(3)
            )
        );

        expect.Equal(1, host.Renderer.ApplyLayoutCalls, "only styled widget receives ApplyLayout");

        var vstack = (FakeElement)host.Container.ChildAt(0);
        var plain = (FakeElement)vstack.ChildAt(0);
        var styled = (FakeElement)vstack.ChildAt(1);

        expect.IsTrue(plain.Style is null, "plain widget allocates no style");
        expect.Equal(8, styled.Style!.PaddingTop, "padding top");
        expect.Equal(12, styled.Style.PaddingLeft, "padding left");
        expect.Equal(4, styled.Style.MarginBottom, "margin bottom");
        expect.Equal(100, styled.Style.Width, "width");
        expect.Equal(40, styled.Style.Height, "height");
        expect.IsTrue(styled.Style.Fill, "fill");
        expect.Equal("#111", styled.Style.Background, "background");
        expect.Equal("#fff", styled.Style.Foreground, "foreground");
        expect.Equal(Alignment.Center, styled.Style.AlignItems, "align");
        expect.Equal(1, styled.Style.GridRow, "grid row");
        expect.Equal(2, styled.Style.GridColumn, "grid column");
        expect.Equal(2, styled.Style.GridRowSpan, "grid row span");
        expect.Equal(3, styled.Style.GridColumnSpan, "grid column span");
    }

    private static void VisibilityModifierSupportsStaticAndReactiveValues(IExpect expect)
    {
        var host = new FakeHost();
        var shown = Reactivity.Signal(false);
        var extra = Reactivity.Signal(true);

        host.Mount(
            new VStack().Children(
                new Label("always hidden").Visible(false),
                new Label("from signal").BindVisible(shown),
                new Label("from func").BindVisible(() => shown.Value && extra.Value)
            )
        );

        expect.Equal(
            "vstack(label\"always hidden\"[hidden] label\"from signal\"[hidden] label\"from func\"[hidden])",
            host.Print(),
            "initial visibility"
        );

        shown.Value = true;
        Reactivity.Flush();

        expect.Equal(
            "vstack(label\"always hidden\"[hidden] label\"from signal\" label\"from func\")",
            host.Print(),
            "after signal becomes true"
        );

        extra.Value = false;
        Reactivity.Flush();

        expect.Equal(
            "vstack(label\"always hidden\"[hidden] label\"from signal\" label\"from func\"[hidden])",
            host.Print(),
            "after computed condition becomes false"
        );
    }

    private static void ButtonBindsTextDisabledStateAndHandlesClicks(IExpect expect)
    {
        var host = new FakeHost();
        var count = Reactivity.Signal(0);
        var locked = Reactivity.Computed(() => count.Value >= 2);

        host.Mount(
            new Button()
                .BindText(count, n => $"Count {n}")
                .BindDisabled(locked)
                .OnClick(() => count.Update(n => n + 1))
        );

        var button = (FakeElement)host.Container.ChildAt(0);

        expect.Equal("button\"Count 0\"", host.Print(), "initial");

        button.Click();
        Reactivity.Flush();

        expect.Equal("button\"Count 1\"", host.Print(), "after first click");

        button.Click();
        Reactivity.Flush();

        expect.Equal("button\"Count 2\"[disabled]", host.Print(), "disabled at limit");
    }

    private static void TextInputSupportsOneWayAndTwoWayBindings(IExpect expect)
    {
        var host = new FakeHost();
        var text = Reactivity.Signal("Ada");
        var mirrored = Reactivity.Computed(() => text.Value.ToUpperInvariant());

        host.Mount(
            new HStack().Children(
                new TextInput("Name").BindValue(text),
                new TextInput("Mirror").BindValue(mirrored).Disabled()
            )
        );

        var stack = (FakeElement)host.Container.ChildAt(0);
        var editor = (FakeElement)stack.ChildAt(0);

        expect.Equal("Name", editor.Placeholder, "placeholder");
        expect.Equal("hstack(input\"Ada\" input\"ADA\"[disabled])", host.Print(), "initial");

        editor.Type("Grace");
        Reactivity.Flush();

        expect.Equal("Grace", text.Peek(), "two-way writes signal");
        expect.Equal("hstack(input\"Grace\" input\"GRACE\"[disabled])", host.Print(), "mirrored");

        text.Value = "Lin";
        Reactivity.Flush();

        expect.Equal(
            "hstack(input\"Lin\" input\"LIN\"[disabled])",
            host.Print(),
            "signal updates input"
        );
    }

    private static void CheckboxSupportsOneWayAndTwoWayBindings(IExpect expect)
    {
        var host = new FakeHost();
        var enabled = Reactivity.Signal(false);
        var inverted = Reactivity.Computed(() => !enabled.Value);

        host.Mount(
            new HStack().Children(
                new Checkbox("Two-way").BindChecked(enabled),
                new Checkbox("One-way").BindChecked(inverted)
            )
        );

        var stack = (FakeElement)host.Container.ChildAt(0);
        var box = (FakeElement)stack.ChildAt(0);

        expect.Equal("hstack(checkbox checkbox[checked])", host.Print(), "initial");

        box.Toggle(true);
        Reactivity.Flush();

        expect.IsTrue(enabled.Peek(), "two-way writes signal");
        expect.Equal("hstack(checkbox[checked] checkbox)", host.Print(), "after toggle");

        enabled.Value = false;
        Reactivity.Flush();

        expect.Equal("hstack(checkbox checkbox[checked])", host.Print(), "signal updates checkbox");
    }

    private static void MountHooksRunInRegistrationOrder(IExpect expect)
    {
        var host = new FakeHost();
        var log = new List<string>();
        var widget = new Label("hooked");

        widget.AddMountHook(native => log.Add($"first:{((FakeElement)native).Text}"));
        widget.AddMountHook(native => log.Add($"second:{((FakeElement)native).Text}"));
        widget.AddMountHook(_ => log.Add("third"));

        host.Mount(widget);

        expect.Equal(
            "first:hooked,second:hooked,third",
            string.Join(",", log),
            "hooks run in registration order"
        );
    }
}
