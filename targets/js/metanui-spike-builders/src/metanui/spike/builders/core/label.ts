import { isType, type ClassType } from "metano-runtime";
import { IReadable$runtimeType, type IReadable } from "metanui-reactive/metanui/reactive";
import { fused } from "./bindings.js";
import { ElementWidget } from "./element-widget.js";
import type { MountContext } from "./mount-context.js";

let Label$rt: ClassType<Label> | undefined;

export class Label extends ElementWidget {
  declare private _text: string;
  declare private _textBinding: (() => string) | null;
  declare private _fontSize: number | null;
  declare private _bold: boolean;

  constructor(text: string = "") {
    super();
    this._text = text;
    this._textBinding = null;
    this._fontSize = null;
    this._bold = false;
  }

  static override get $runtimeType(): ClassType<Label> {
    return (Label$rt ??= {
      kind: "class",
      name: "Label",
      fullName: "Metanui.Spike.Builders.Core.Label",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: Label,
      base: () => ElementWidget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is Label => v instanceof Label,
    });
  }

  text(value: string): Label {
    this._text = value;
    this._textBinding = null;

    return this;
  }

  bindTextSourceFormat<T>(source: IReadable<T>, format: (arg: T) => string): Label {
    this._textBinding = () => format(source.value);

    return this;
  }

  bindTextSource(source: IReadable<string>): Label {
    this._textBinding = () => source.value;

    return this;
  }

  bindTextRead(read: () => string): Label {
    this._textBinding = read;

    return this;
  }

  bindText<T>(source: IReadable<T>, format: (arg: T) => string): Label;
  bindText(source: IReadable<string>): Label;
  bindText(read: () => string): Label;
  bindText(...args: unknown[]): any {
    if (args.length === 2 && isType(args[0], IReadable$runtimeType) && typeof args[1] === "function") {
      return this.bindTextSourceFormat(args[0] as any, args[1] as any);
    }

    if (args.length === 1 && isType(args[0], IReadable$runtimeType)) {
      return this.bindTextSource(args[0] as IReadable<string>);
    }

    if (args.length === 1 && typeof args[0] === "function") {
      return this.bindTextRead(args[0] as () => string);
    }

    throw new Error("No matching overload for bindText");
  }

  fontSize(size: number): Label {
    this._fontSize = size;

    return this;
  }

  bold(bold: boolean = true): Label {
    this._bold = bold;

    return this;
  }

  override mount(context: MountContext): void {
    const element = context.renderer.createLabel(this._text, this._fontSize, this._bold);

    if (this._textBinding != null) {
      const read = this._textBinding;
      fused(() => context.renderer.setLabelText(element, read()));
    }

    this.finishMount(context, element);
  }
}
