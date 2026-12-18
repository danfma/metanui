import { Scenario, type IExpect } from "metanui-reactive-scenarios/metanui/reactive/scenarios";
import type { IWidgetRenderer } from "metanui-ui/metanui/ui";
import type { IWidgetRendererProbe } from "./i-widget-renderer-probe.js";

export class RendererContractScenarios {
  private constructor() { }

  static for(platform: string, createRenderer: () => IWidgetRenderer, probe: IWidgetRendererProbe): Scenario[] {
    return [new Scenario(`${platform} renderer: an anchor is a placeholder child`, (expect: IExpect) => RendererContractScenarios.anAnchorIsAPlaceholderChild(expect, createRenderer(), probe)), new Scenario(`${platform} renderer: a null anchor appends`, (expect: IExpect) => RendererContractScenarios.aNullAnchorAppends(expect, createRenderer(), probe)), new Scenario(`${platform} renderer: insert goes before the anchor`, (expect: IExpect) => RendererContractScenarios.insertGoesBeforeTheAnchor(expect, createRenderer(), probe)), new Scenario(`${platform} renderer: an existing child is moved before the anchor`, (expect: IExpect) => RendererContractScenarios.anExistingChildIsMovedBeforeTheAnchor(expect, createRenderer(), probe)), new Scenario(`${platform} renderer: an existing child is moved last by a null anchor`, (expect: IExpect) => RendererContractScenarios.anExistingChildIsMovedLastByANullAnchor(expect, createRenderer(), probe)), new Scenario(`${platform} renderer: remove takes the child out`, (expect: IExpect) => RendererContractScenarios.removeTakesTheChildOut(expect, createRenderer(), probe)), new Scenario(`${platform} renderer: label is created and text is updated`, (expect: IExpect) => RendererContractScenarios.labelIsCreatedAndTextIsUpdated(expect, createRenderer(), probe)), new Scenario(`${platform} renderer: button updates text, disabled state, and invokes click`, (expect: IExpect) => RendererContractScenarios.buttonUpdatesTextDisabledStateAndInvokesClick(expect, createRenderer(), probe)), new Scenario(`${platform} renderer: text input updates value, disabled state, and notifies input`, (expect: IExpect) => RendererContractScenarios.textInputUpdatesValueDisabledStateAndNotifiesInput(expect, createRenderer(), probe)), new Scenario(`${platform} renderer: checkbox updates checked state and notifies change`, (expect: IExpect) => RendererContractScenarios.checkboxUpdatesCheckedStateAndNotifiesChange(expect, createRenderer(), probe)), new Scenario(`${platform} renderer: set visible hides and restores element`, (expect: IExpect) => RendererContractScenarios.setVisibleHidesAndRestoresElement(expect, createRenderer(), probe))];
  }

  private static anAnchorIsAPlaceholderChild(expect: IExpect, renderer: IWidgetRenderer, probe: IWidgetRendererProbe): void {
    const parent = probe.createParent();
    const anchor = renderer.createAnchor();
    renderer.insert(parent, anchor, null);
    expect.isTrue(probe.isAnchor(anchor), "is anchor");
    expect.isTrue(!probe.isAnchor(renderer.createLabel("a", 0, false)), "label is not anchor");
    expect.equal("^", RendererContractScenarios.print(probe, parent), "children");
  }

  private static aNullAnchorAppends(expect: IExpect, renderer: IWidgetRenderer, probe: IWidgetRendererProbe): void {
    const parent = RendererContractScenarios.parentWith(renderer, probe, "a", "b");
    renderer.insert(parent, renderer.createLabel("c", 0, false), null);
    expect.equal("a b c", RendererContractScenarios.print(probe, parent), "children");
  }

  private static insertGoesBeforeTheAnchor(expect: IExpect, renderer: IWidgetRenderer, probe: IWidgetRendererProbe): void {
    const parent = probe.createParent();
    const anchor = renderer.createAnchor();
    renderer.insert(parent, anchor, null);
    renderer.insert(parent, renderer.createLabel("a", 0, false), anchor);
    renderer.insert(parent, renderer.createLabel("b", 0, false), anchor);
    expect.equal("a b ^", RendererContractScenarios.print(probe, parent), "children");
  }

  private static anExistingChildIsMovedBeforeTheAnchor(expect: IExpect, renderer: IWidgetRenderer, probe: IWidgetRendererProbe): void {
    const parent = RendererContractScenarios.parentWith(renderer, probe, "a", "b", "c");
    renderer.insert(parent, probe.childAt(parent, 2), probe.childAt(parent, 0));
    expect.equal("c a b", RendererContractScenarios.print(probe, parent), "children");
  }

  private static anExistingChildIsMovedLastByANullAnchor(expect: IExpect, renderer: IWidgetRenderer, probe: IWidgetRendererProbe): void {
    const parent = RendererContractScenarios.parentWith(renderer, probe, "a", "b", "c");
    renderer.insert(parent, probe.childAt(parent, 0), null);
    expect.equal("b c a", RendererContractScenarios.print(probe, parent), "children");
  }

  private static removeTakesTheChildOut(expect: IExpect, renderer: IWidgetRenderer, probe: IWidgetRendererProbe): void {
    const parent = RendererContractScenarios.parentWith(renderer, probe, "a", "b", "c");
    renderer.remove(parent, probe.childAt(parent, 1));
    expect.equal("a c", RendererContractScenarios.print(probe, parent), "children");
  }

  private static labelIsCreatedAndTextIsUpdated(expect: IExpect, renderer: IWidgetRenderer, probe: IWidgetRendererProbe): void {
    const label = renderer.createLabel("a", 0, false);
    expect.equal("a", probe.labelText(label), "created");
    renderer.setLabelText(label, "b");
    expect.equal("b", probe.labelText(label), "updated");
  }

  private static buttonUpdatesTextDisabledStateAndInvokesClick(expect: IExpect, renderer: IWidgetRenderer, probe: IWidgetRendererProbe): void {
    let clicks = 0;
    const button = renderer.createButton("go", false);
    renderer.onButtonClick(button, () => clicks = (clicks + 1) | 0);
    expect.equal("go", probe.buttonText(button), "initial text");
    expect.isTrue(!probe.buttonDisabled(button), "initially enabled");
    probe.triggerClick(button);
    renderer.setButtonText(button, "save");
    renderer.setButtonDisabled(button, true);
    expect.equal(1, clicks, "click handler invoked");
    expect.equal("save", probe.buttonText(button), "updated text");
    expect.isTrue(probe.buttonDisabled(button), "disabled");
  }

  private static textInputUpdatesValueDisabledStateAndNotifiesInput(expect: IExpect, renderer: IWidgetRenderer, probe: IWidgetRendererProbe): void {
    let seen = "";
    const input = renderer.createTextInput("name", "a", false);
    renderer.onTextInput(input, (value: string) => seen = value);
    expect.equal("a", probe.inputValue(input), "initial value");
    expect.isTrue(!probe.inputDisabled(input), "initially enabled");
    probe.triggerInput(input, "typed");
    expect.equal("typed", seen, "input handler invoked");
    renderer.setTextInputValue(input, "b");
    renderer.setTextInputDisabled(input, true);
    expect.equal("b", probe.inputValue(input), "updated value");
    expect.isTrue(probe.inputDisabled(input), "disabled");
  }

  private static checkboxUpdatesCheckedStateAndNotifiesChange(expect: IExpect, renderer: IWidgetRenderer, probe: IWidgetRendererProbe): void {
    let seen = false;
    const checkbox = renderer.createCheckbox("flag", false);
    renderer.onCheckboxChanged(checkbox, (value: boolean) => seen = value);
    expect.isTrue(!probe.checkboxChecked(checkbox), "initially unchecked");
    probe.triggerCheckbox(checkbox, true);
    expect.isTrue(seen, "change handler invoked");
    renderer.setCheckboxChecked(checkbox, false);
    expect.isTrue(!probe.checkboxChecked(checkbox), "updated checked");
  }

  private static setVisibleHidesAndRestoresElement(expect: IExpect, renderer: IWidgetRenderer, probe: IWidgetRendererProbe): void {
    const stack = renderer.createStack(true, 0);
    expect.isTrue(probe.isVisible(stack), "visible by default");
    renderer.setVisible(stack, false);
    expect.isTrue(!probe.isVisible(stack), "hidden");
    renderer.setVisible(stack, true);
    expect.isTrue(probe.isVisible(stack), "restored");
  }

  private static parentWith(renderer: IWidgetRenderer, probe: IWidgetRendererProbe, ...labels: string[]): Object {
    const parent = probe.createParent();
    for (const text of labels) {
      renderer.insert(parent, renderer.createLabel(text, 0, false), null);
    }

    return parent;
  }

  private static print(probe: IWidgetRendererProbe, parent: Object): string {
    let printed = "";
    for (let index = 0; index < probe.childCount(parent); index++) {
      const child = probe.childAt(parent, index);
      const part = probe.isAnchor(child) ? "^" : probe.labelText(child);
      printed = printed.length === 0 ? part : `${printed ?? ""} ${part ?? ""}`;
    }

    return printed;
  }
}
