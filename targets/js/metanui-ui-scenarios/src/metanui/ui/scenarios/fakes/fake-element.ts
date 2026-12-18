import { List, throwModified } from "metano-runtime/system/collections";
import type { ClassType } from "metano-runtime";
import { InvalidOperationException } from "metano-runtime/system/exceptions/invalid-operation-exception";
import type { ElementStyle } from "metanui-ui/metanui/ui";
import { FakeNode } from "./fake-node.js";

let FakeElement$rt: ClassType<FakeElement> | undefined;

export class FakeElement extends FakeNode {
  declare readonly tag: string;
  declare private readonly _children: List<FakeNode>;
  declare text: string;
  declare fontSize: number;
  declare bold: boolean;
  declare disabled: boolean;
  declare placeholder: string;
  declare value: string;
  declare checked: boolean;
  declare visible: boolean;
  declare vertical: boolean;
  declare rows: string | null;
  declare columns: string | null;
  declare spacing: number;
  declare borderWidth: number;
  declare borderColor: string | null;
  declare cornerRadius: number;
  declare style: ElementStyle | null;
  declare clickHandler: (() => void) | null;
  declare inputHandler: ((obj: string) => void) | null;
  declare changedHandler: ((obj: boolean) => void) | null;

  constructor(tag: string) {
    super();
    this.tag = tag;
    this._children = List.of<FakeNode>([]);
    this.text = "";
    this.fontSize = 0;
    this.bold = false;
    this.disabled = false;
    this.placeholder = "";
    this.value = "";
    this.checked = false;
    this.visible = true;
    this.vertical = false;
    this.rows = null;
    this.columns = null;
    this.spacing = 0;
    this.borderWidth = 0;
    this.borderColor = null;
    this.cornerRadius = 0;
    this.style = null;
    this.clickHandler = null;
    this.inputHandler = null;
    this.changedHandler = null;
  }

  static override get $runtimeType(): ClassType<FakeElement> {
    return (FakeElement$rt ??= {
      kind: "class",
      name: "FakeElement",
      fullName: "Metanui.Ui.Scenarios.Fakes.FakeElement",
      namespace: "Metanui.Ui.Scenarios.Fakes",
      ctor: FakeElement,
      base: () => FakeNode.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is FakeElement => v instanceof FakeElement,
    });
  }

  get childCount(): number {
    return this._children.count;
  }

  childAt(index: number): FakeNode {
    return this._children.get(index);
  }

  click(): void {
    const handler = this.clickHandler;

    if (handler != null) {
      handler();
    }
  }

  type(value: string): void {
    this.value = value;
    const handler = this.inputHandler;

    if (handler != null) {
      handler(value);
    }
  }

  toggle(isChecked: boolean): void {
    this.checked = isChecked;
    const handler = this.changedHandler;

    if (handler != null) {
      handler(isChecked);
    }
  }

  override print(): string {
    const visibility = this.visible ? "" : "[hidden]";

    if (this.tag === "label") {
      return `label"${this.text}"${visibility ?? ""}`;
    }

    if (this.tag === "button") {
      const disabled = this.disabled ? "[disabled]" : "";

      return `button"${this.text}"${disabled ?? ""}${visibility ?? ""}`;
    }

    if (this.tag === "input") {
      const disabled = this.disabled ? "[disabled]" : "";

      return `input"${this.value}"${disabled ?? ""}${visibility ?? ""}`;
    }

    if (this.tag === "checkbox") {
      const state = this.checked ? "[checked]" : "";

      return `checkbox${state ?? ""}${visibility ?? ""}`;
    }

    const text = this.text.length === 0 ? "" : `"${this.text}"`;
    const children = this.printChildren();
    const content = children.length === 0 ? "" : `(${children ?? ""})`;

    return `${this.tag}${text ?? ""}${content ?? ""}${visibility ?? ""}`;
  }

  printChildren(): string {
    let printed = "";
    {
      const $c = typeof __METANO_CHECKS__ === "undefined" || __METANO_CHECKS__;
      const $l = this._children;
      const $a = $l._items;
      const $n = $a.length;
      const $v = $c ? $l._version : 0;
      for (let $i = 0; ; $i++) {
        if ($c && ($l._version !== $v || $a.length !== $n)) throwModified();
        if ($i === $n) break;
        const child = $a[$i]!;
        const part = child.print();

        if (part.length === 0) {
          continue;
        }

        printed = printed.length === 0 ? part : `${printed ?? ""} ${part ?? ""}`;
      }
    }

    return printed;
  }

  /** @internal */
  insertBefore(node: FakeNode, anchor: FakeNode | null): void {
    if ((node === anchor)) {
      return;
    }

    node.parent?.removeChild(node);
    const index = anchor == null ? this._children.count : this.indexOf(anchor);
    this._children.insert(index, node);
    node.parent = this;
  }

  /** @internal */
  removeChild(node: FakeNode): void {
    this._children.removeAt(this.indexOf(node));
    node.parent = null;
  }

  private indexOf(node: FakeNode): number {
    const index = this._children.indexOf(node);

    if (index < 0) {
      throw new InvalidOperationException(`The node is not a child of ${this.tag}.`);
    }

    return index;
  }
}
