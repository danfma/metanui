import { castTo, type ClassType } from "metano-runtime";
import { InvalidOperationException } from "metano-runtime/system/exceptions/invalid-operation-exception";
import { IWidgetRenderer$runtimeType, type ElementStyle, type IWidgetRenderer } from "metanui-ui/metanui/ui";
import { FakeAnchor } from "./fake-anchor.js";
import { FakeElement } from "./fake-element.js";
import { FakeNode } from "./fake-node.js";

let FakeWidgetRenderer$rt: ClassType<FakeWidgetRenderer> | undefined;

export class FakeWidgetRenderer implements IWidgetRenderer {
  declare moves: number;
  declare applyLayoutCalls: number;

  constructor() {
    this.moves = 0;
    this.applyLayoutCalls = 0;
  }

  static get $runtimeType(): ClassType<FakeWidgetRenderer> {
    return (FakeWidgetRenderer$rt ??= {
      kind: "class",
      name: "FakeWidgetRenderer",
      fullName: "Metanui.Ui.Scenarios.Fakes.FakeWidgetRenderer",
      namespace: "Metanui.Ui.Scenarios.Fakes",
      ctor: FakeWidgetRenderer,
      interfaces: [
        () => IWidgetRenderer$runtimeType,
      ],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      create: () => new FakeWidgetRenderer(),
      test: (v: unknown): v is FakeWidgetRenderer => v instanceof FakeWidgetRenderer,
    });
  }

  createAnchor(): Object {
    return new FakeAnchor();
  }

  insert(parent: Object, node: Object, before: Object | null): void {
    const child = castTo<FakeNode>(node, FakeNode);

    if (child.parent != null) {
      this.moves = (this.moves + 1) | 0;
    }

    castTo<FakeElement>(parent, FakeElement).insertBefore(child, castTo<FakeNode>(before, FakeNode));
  }

  remove(parent: Object, node: Object): void {
    const child = castTo<FakeNode>(node, FakeNode);

    if (child.parent !== parent) {
      throw new InvalidOperationException("The node to remove is not a child of the parent.");
    }

    castTo<FakeElement>(parent, FakeElement).removeChild(child);
  }

  createStack(vertical: boolean, spacing: number): Object {
    const receiver$temp$0 = new FakeElement(vertical ? "vstack" : "hstack");
    receiver$temp$0.vertical = vertical;
    receiver$temp$0.spacing = spacing;

    return receiver$temp$0;
  }

  createGrid(rows: string | null, columns: string | null, spacing: number): Object {
    const receiver$temp$0 = new FakeElement("grid");
    receiver$temp$0.rows = rows;
    receiver$temp$0.columns = columns;
    receiver$temp$0.spacing = spacing;

    return receiver$temp$0;
  }

  createBorder(borderWidth: number, borderColor: string | null, cornerRadius: number): Object {
    const receiver$temp$0 = new FakeElement("border");
    receiver$temp$0.borderWidth = borderWidth;
    receiver$temp$0.borderColor = borderColor;
    receiver$temp$0.cornerRadius = cornerRadius;

    return receiver$temp$0;
  }

  createLabel(text: string, fontSize: number, bold: boolean): Object {
    const receiver$temp$0 = new FakeElement("label");
    receiver$temp$0.text = text;
    receiver$temp$0.fontSize = fontSize;
    receiver$temp$0.bold = bold;

    return receiver$temp$0;
  }

  setLabelText(node: Object, value: string): void {
    castTo<FakeElement>(node, FakeElement).text = value;
  }

  createButton(text: string, disabled: boolean): Object {
    const receiver$temp$0 = new FakeElement("button");
    receiver$temp$0.text = text;
    receiver$temp$0.disabled = disabled;

    return receiver$temp$0;
  }

  setButtonText(node: Object, value: string): void {
    castTo<FakeElement>(node, FakeElement).text = value;
  }

  setButtonDisabled(node: Object, disabled: boolean): void {
    castTo<FakeElement>(node, FakeElement).disabled = disabled;
  }

  onButtonClick(node: Object, handler: () => void): void {
    castTo<FakeElement>(node, FakeElement).clickHandler = handler;
  }

  createTextInput(placeholder: string, value: string, disabled: boolean): Object {
    const receiver$temp$0 = new FakeElement("input");
    receiver$temp$0.placeholder = placeholder;
    receiver$temp$0.value = value;
    receiver$temp$0.disabled = disabled;

    return receiver$temp$0;
  }

  setTextInputValue(node: Object, value: string): void {
    castTo<FakeElement>(node, FakeElement).value = value;
  }

  setTextInputDisabled(node: Object, disabled: boolean): void {
    castTo<FakeElement>(node, FakeElement).disabled = disabled;
  }

  onTextInput(node: Object, handler: (obj: string) => void): void {
    castTo<FakeElement>(node, FakeElement).inputHandler = handler;
  }

  createCheckbox(label: string, isChecked: boolean): Object {
    const receiver$temp$0 = new FakeElement("checkbox");
    receiver$temp$0.text = label;
    receiver$temp$0.checked = isChecked;

    return receiver$temp$0;
  }

  setCheckboxChecked(node: Object, value: boolean): void {
    castTo<FakeElement>(node, FakeElement).checked = value;
  }

  onCheckboxChanged(node: Object, handler: (obj: boolean) => void): void {
    castTo<FakeElement>(node, FakeElement).changedHandler = handler;
  }

  applyLayout(node: Object, style: ElementStyle): void {
    this.applyLayoutCalls = (this.applyLayoutCalls + 1) | 0;
    castTo<FakeElement>(node, FakeElement).style = style;
  }

  setVisible(node: Object, visible: boolean): void {
    castTo<FakeElement>(node, FakeElement).visible = visible;
  }
}
