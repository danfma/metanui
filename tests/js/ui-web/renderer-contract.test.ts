import { afterAll, test } from "bun:test";
import { type FakeNode, installFakeDocument } from "metanui-fake-dom";
import { ScenarioRunner } from "metanui-reactive-scenarios/metanui/reactive/scenarios";
import { bunExpect } from "metanui-test-support";
import {
  type IWidgetRendererProbe,
  RendererContractScenarios,
} from "metanui-ui-scenarios/metanui/ui/scenarios/renderer-contract";
import { DomWidgetRenderer } from "metanui-ui-web/metanui/ui/web";

// The IWidgetRenderer contract scenarios from Metanui.Ui.Scenarios, run against DomWidgetRenderer.

const fakeDocument = installFakeDocument();

const node = (handle: unknown) => handle as FakeNode;

const domProbe: IWidgetRendererProbe = {
  createParent: () => fakeDocument.document.createElement("div"),
  childCount: (parent: unknown) => node(parent).childNodes.length,
  childAt: (parent: unknown, index: number) => node(parent).childNodes[index]!,
  isAnchor: (candidate: unknown) => node(candidate).nodeName === "#comment",
  labelText: (label: unknown) => node(label).textContent,
  buttonText: (button: unknown) => node(button).textContent,
  buttonDisabled: (button: unknown) => node(button).disabled,
  triggerClick: (button: unknown) => node(button).dispatch("click"),
  inputValue: (input: unknown) => node(input).value,
  inputDisabled: (input: unknown) => node(input).disabled,
  triggerInput: (input: unknown, value: string) => {
    const target = node(input);

    target.value = value;
    target.dispatch("input");
  },
  checkboxChecked: (checkbox: unknown) => node(checkbox).checked,
  triggerCheckbox: (checkbox: unknown, isChecked: boolean) => {
    const target = node(checkbox);

    target.checked = isChecked;
    target.dispatch("change");
  },
  isVisible: (element: unknown) => node(element).style.getPropertyValue("display") !== "none",
};

afterAll(() => {
  fakeDocument.uninstall();
});

for (const scenario of RendererContractScenarios.for("dom", () => new DomWidgetRenderer(), domProbe)) {
  test(scenario.name, () => ScenarioRunner.run(scenario, bunExpect));
}
