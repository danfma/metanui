import { implementsInterface, type InterfaceType } from "metano-runtime";

export interface IWidgetRendererProbe {
  createParent(): Object;
  childCount(parent: Object): number;
  childAt(parent: Object, index: number): Object;
  isAnchor(node: Object): boolean;
  labelText(label: Object): string;
  buttonText(button: Object): string;
  buttonDisabled(button: Object): boolean;
  triggerClick(button: Object): void;
  inputValue(input: Object): string;
  inputDisabled(input: Object): boolean;
  triggerInput(input: Object, value: string): void;
  checkboxChecked(checkbox: Object): boolean;
  triggerCheckbox(checkbox: Object, isChecked: boolean): void;
  isVisible(element: Object): boolean;
}

export const IWidgetRendererProbe$runtimeType: InterfaceType<IWidgetRendererProbe> = {
  kind: "interface",
  name: "IWidgetRendererProbe",
  fullName: "Metanui.Ui.Scenarios.RendererContract.IWidgetRendererProbe",
  namespace: "Metanui.Ui.Scenarios.RendererContract",
  baseInterfaces: [],
  plainImplementers: [],
  test: (v: unknown): v is IWidgetRendererProbe => implementsInterface(v, IWidgetRendererProbe$runtimeType),
};
