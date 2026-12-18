import { castTo, type ClassType } from "metano-runtime";
import { IWidgetRendererProbe$runtimeType, type IWidgetRendererProbe } from "../renderer-contract/i-widget-renderer-probe.js";
import { FakeAnchor } from "./fake-anchor.js";
import { FakeElement } from "./fake-element.js";

let FakeWidgetRendererProbe$rt: ClassType<FakeWidgetRendererProbe> | undefined;

export class FakeWidgetRendererProbe implements IWidgetRendererProbe {
  static get $runtimeType(): ClassType<FakeWidgetRendererProbe> {
    return (FakeWidgetRendererProbe$rt ??= {
      kind: "class",
      name: "FakeWidgetRendererProbe",
      fullName: "Metanui.Ui.Scenarios.Fakes.FakeWidgetRendererProbe",
      namespace: "Metanui.Ui.Scenarios.Fakes",
      ctor: FakeWidgetRendererProbe,
      interfaces: [
        () => IWidgetRendererProbe$runtimeType,
      ],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      create: () => new FakeWidgetRendererProbe(),
      test: (v: unknown): v is FakeWidgetRendererProbe => v instanceof FakeWidgetRendererProbe,
    });
  }

  createParent(): Object {
    return new FakeElement("div");
  }

  childCount(parent: Object): number {
    return castTo<FakeElement>(parent, FakeElement).childCount;
  }

  childAt(parent: Object, index: number): Object {
    return castTo<FakeElement>(parent, FakeElement).childAt(index);
  }

  isAnchor(node: Object): boolean {
    return node instanceof FakeAnchor;
  }

  labelText(label: Object): string {
    return castTo<FakeElement>(label, FakeElement).text;
  }

  buttonText(button: Object): string {
    return castTo<FakeElement>(button, FakeElement).text;
  }

  buttonDisabled(button: Object): boolean {
    return castTo<FakeElement>(button, FakeElement).disabled;
  }

  triggerClick(button: Object): void {
    castTo<FakeElement>(button, FakeElement).click();
  }

  inputValue(input: Object): string {
    return castTo<FakeElement>(input, FakeElement).value;
  }

  inputDisabled(input: Object): boolean {
    return castTo<FakeElement>(input, FakeElement).disabled;
  }

  triggerInput(input: Object, value: string): void {
    castTo<FakeElement>(input, FakeElement).type(value);
  }

  checkboxChecked(checkbox: Object): boolean {
    return castTo<FakeElement>(checkbox, FakeElement).checked;
  }

  triggerCheckbox(checkbox: Object, isChecked: boolean): void {
    castTo<FakeElement>(checkbox, FakeElement).toggle(isChecked);
  }

  isVisible(element: Object): boolean {
    return castTo<FakeElement>(element, FakeElement).visible;
  }
}
