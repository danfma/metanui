import { castTo } from "metano-runtime";
import { List } from "metano-runtime/system/collections";
import { Scenario, type IExpect } from "metanui-reactive-scenarios/metanui/reactive/scenarios";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { Alignment, Border, Button, Checkbox, Grid, HStack, Label, TextInput, VStack, alignCenter, background, bindVisible, column, columnSpan, empty, fill, foreground, group, height, margin, padding, row, rowSpan, visible, width } from "metanui-ui/metanui/ui";
import { FakeElement } from "./fakes/fake-element.js";
import { FakeHost } from "./fakes/fake-host.js";

export class WidgetScenarios {
  static readonly all: Scenario[] = [new Scenario("static widget tree is mounted in order", WidgetScenarios.staticWidgetTreeIsMountedInOrder), new Scenario("layout modifiers apply when set and skip untouched widgets", WidgetScenarios.layoutModifiersApplyWhenSetAndSkipUntouchedWidgets), new Scenario("visibility modifier supports static and reactive values", WidgetScenarios.visibilityModifierSupportsStaticAndReactiveValues), new Scenario("button binds text, disabled state, and handles clicks", WidgetScenarios.buttonBindsTextDisabledStateAndHandlesClicks), new Scenario("text input supports one-way and two-way bindings", WidgetScenarios.textInputSupportsOneWayAndTwoWayBindings), new Scenario("checkbox supports one-way and two-way bindings", WidgetScenarios.checkboxSupportsOneWayAndTwoWayBindings), new Scenario("mount hooks run in registration order", WidgetScenarios.mountHooksRunInRegistrationOrder)];

  private constructor() { }

  private static staticWidgetTreeIsMountedInOrder(expect: IExpect): void {
    const host = new FakeHost();
    host.mount(new VStack(8).children(new HStack(4).children(new Label("a"), empty(), new Label("b")), new Border().borderWidth(1).cornerRadius(6).child(new Label("boxed")), new Grid("Auto", "*, Auto", 6).children(column(row(new Label("cell0"), 0), 0), column(row(new Label("cell1"), 0), 1)), group(new Label("grouped1"), new Label("grouped2"))));
    expect.equal("vstack(hstack(label\"a\" label\"b\") border(label\"boxed\") grid(label\"cell0\" label\"cell1\") label\"grouped1\" label\"grouped2\")", host.print(), "tree");
  }

  private static layoutModifiersApplyWhenSetAndSkipUntouchedWidgets(expect: IExpect): void {
    const host = new FakeHost();
    host.mount(new VStack().children(new Label("plain"), columnSpan(rowSpan(column(row(alignCenter(foreground(background(fill(height(width(margin<Label>(padding<Label>(new Label("styled"), 8, 12), 4), 100), 40)), "#111"), "#fff")), 1), 2), 2), 3)));
    expect.equal(1, host.renderer.applyLayoutCalls, "only styled widget receives ApplyLayout");
    const vstack = castTo<FakeElement>(host.container.childAt(0), FakeElement);
    const plain = castTo<FakeElement>(vstack.childAt(0), FakeElement);
    const styled = castTo<FakeElement>(vstack.childAt(1), FakeElement);
    expect.isTrue(plain.style == null, "plain widget allocates no style");
    expect.equal(8, styled.style!.paddingTop, "padding top");
    expect.equal(12, styled.style!.paddingLeft, "padding left");
    expect.equal(4, styled.style!.marginBottom, "margin bottom");
    expect.equal(100, styled.style!.width, "width");
    expect.equal(40, styled.style!.height, "height");
    expect.isTrue(styled.style!.fill, "fill");
    expect.equal("#111", styled.style!.background, "background");
    expect.equal("#fff", styled.style!.foreground, "foreground");
    expect.equal(Alignment.Center, styled.style!.alignItems, "align");
    expect.equal(1, styled.style!.gridRow, "grid row");
    expect.equal(2, styled.style!.gridColumn, "grid column");
    expect.equal(2, styled.style!.gridRowSpan, "grid row span");
    expect.equal(3, styled.style!.gridColumnSpan, "grid column span");
  }

  private static visibilityModifierSupportsStaticAndReactiveValues(expect: IExpect): void {
    const host = new FakeHost();
    const shown = Reactivity.signal(false);
    const extra = Reactivity.signal(true);
    host.mount(new VStack().children(visible(new Label("always hidden"), false), bindVisible<Label>(new Label("from signal"), shown), bindVisible<Label>(new Label("from func"), () => shown.value && extra.value)));
    expect.equal("vstack(label\"always hidden\"[hidden] label\"from signal\"[hidden] label\"from func\"[hidden])", host.print(), "initial visibility");
    shown.value = true;
    Reactivity.flush();
    expect.equal("vstack(label\"always hidden\"[hidden] label\"from signal\" label\"from func\")", host.print(), "after signal becomes true");
    extra.value = false;
    Reactivity.flush();
    expect.equal("vstack(label\"always hidden\"[hidden] label\"from signal\" label\"from func\"[hidden])", host.print(), "after computed condition becomes false");
  }

  private static buttonBindsTextDisabledStateAndHandlesClicks(expect: IExpect): void {
    const host = new FakeHost();
    const count = Reactivity.signal(0);
    const locked = Reactivity.computed(() => count.value >= 2);
    host.mount(new Button().bindTextSourceFormat<number>(count, (n: number) => `Count ${n}`).bindDisabledSource(locked).onClick(() => count.update((n: number) => (n + 1) | 0)));
    const button = castTo<FakeElement>(host.container.childAt(0), FakeElement);
    expect.equal("button\"Count 0\"", host.print(), "initial");
    button.click();
    Reactivity.flush();
    expect.equal("button\"Count 1\"", host.print(), "after first click");
    button.click();
    Reactivity.flush();
    expect.equal("button\"Count 2\"[disabled]", host.print(), "disabled at limit");
  }

  private static textInputSupportsOneWayAndTwoWayBindings(expect: IExpect): void {
    const host = new FakeHost();
    const text = Reactivity.signal("Ada");
    const mirrored = Reactivity.computed(() => text.value.toUpperCase());
    host.mount(new HStack().children(new TextInput("Name").bindValueSignal(text), new TextInput("Mirror").bindValueSource(mirrored).disabled()));
    const stack = castTo<FakeElement>(host.container.childAt(0), FakeElement);
    const editor = castTo<FakeElement>(stack.childAt(0), FakeElement);
    expect.equal("Name", editor.placeholder, "placeholder");
    expect.equal("hstack(input\"Ada\" input\"ADA\"[disabled])", host.print(), "initial");
    editor.type("Grace");
    Reactivity.flush();
    expect.equal("Grace", text.peek(), "two-way writes signal");
    expect.equal("hstack(input\"Grace\" input\"GRACE\"[disabled])", host.print(), "mirrored");
    text.value = "Lin";
    Reactivity.flush();
    expect.equal("hstack(input\"Lin\" input\"LIN\"[disabled])", host.print(), "signal updates input");
  }

  private static checkboxSupportsOneWayAndTwoWayBindings(expect: IExpect): void {
    const host = new FakeHost();
    const enabled = Reactivity.signal(false);
    const inverted = Reactivity.computed(() => !enabled.value);
    host.mount(new HStack().children(new Checkbox("Two-way").bindCheckedSignal(enabled), new Checkbox("One-way").bindCheckedSource(inverted)));
    const stack = castTo<FakeElement>(host.container.childAt(0), FakeElement);
    const box = castTo<FakeElement>(stack.childAt(0), FakeElement);
    expect.equal("hstack(checkbox checkbox[checked])", host.print(), "initial");
    box.toggle(true);
    Reactivity.flush();
    expect.isTrue(enabled.peek(), "two-way writes signal");
    expect.equal("hstack(checkbox[checked] checkbox)", host.print(), "after toggle");
    enabled.value = false;
    Reactivity.flush();
    expect.equal("hstack(checkbox checkbox[checked])", host.print(), "signal updates checkbox");
  }

  private static mountHooksRunInRegistrationOrder(expect: IExpect): void {
    const host = new FakeHost();
    const log = new List<string>();
    const widget = new Label("hooked");
    widget.addMountHook((native: Object) => log.add(`first:${castTo<FakeElement>(native, FakeElement).text}`));
    widget.addMountHook((native: Object) => log.add(`second:${castTo<FakeElement>(native, FakeElement).text}`));
    widget.addMountHook((_: Object) => log.add("third"));
    host.mount(widget);
    expect.equal("first:hooked,second:hooked,third", [...log].join(","), "hooks run in registration order");
  }
}
