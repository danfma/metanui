import { implementsInterface, type InterfaceType } from "metano-runtime";
import type { ElementStyle } from "./element-style.js";

export interface IWidgetRenderer {
  createAnchor(): Object;
  insert(parent: Object, node: Object, before: Object | null): void;
  remove(parent: Object, node: Object): void;
  createStack(vertical: boolean, spacing: number): Object;
  createGrid(rows: string | null, columns: string | null, spacing: number): Object;
  createBorder(borderWidth: number, borderColor: string | null, cornerRadius: number): Object;
  createLabel(text: string, fontSize: number | null, bold: boolean): Object;
  setLabelText(node: Object, value: string): void;
  createButton(text: string, disabled: boolean): Object;
  setButtonText(node: Object, value: string): void;
  setButtonDisabled(node: Object, disabled: boolean): void;
  onButtonClick(node: Object, handler: () => void): void;
  createTextInput(placeholder: string, value: string, disabled: boolean): Object;
  setTextInputValue(node: Object, value: string): void;
  setTextInputDisabled(node: Object, disabled: boolean): void;
  onTextInput(node: Object, handler: (obj: string) => void): void;
  createCheckbox(label: string, isChecked: boolean): Object;
  setCheckboxChecked(node: Object, value: boolean): void;
  onCheckboxChanged(node: Object, handler: (obj: boolean) => void): void;
  applyLayout(node: Object, style: ElementStyle): void;
  setVisible(node: Object, visible: boolean): void;
}

export const IWidgetRenderer$runtimeType: InterfaceType<IWidgetRenderer> = {
  kind: "interface",
  name: "IWidgetRenderer",
  fullName: "Metanui.Spike.Builders.Core.IWidgetRenderer",
  namespace: "Metanui.Spike.Builders.Core",
  baseInterfaces: [],
  plainImplementers: [],
  test: (v: unknown): v is IWidgetRenderer => implementsInterface(v, IWidgetRenderer$runtimeType),
};
