import { isType, type ClassType } from "metano-runtime";
import { IReadable$runtimeType, type IReadable } from "metanui-reactive/metanui/reactive";
import { fused } from "./bindings.js";
import { ElementWidget } from "./element-widget.js";
import type { MountContext } from "./mount-context.js";

let Button$rt: ClassType<Button> | undefined;

export class Button extends ElementWidget {
  declare private _text: string;
  declare private _textBinding: (() => string) | null;
  declare private _disabled: boolean;
  declare private _disabledBinding: (() => boolean) | null;
  declare private _onClick: (() => void) | null;

  constructor(text: string = "") {
    super();
    this._text = text;
    this._textBinding = null;
    this._disabled = false;
    this._disabledBinding = null;
    this._onClick = null;
  }

  static override get $runtimeType(): ClassType<Button> {
    return (Button$rt ??= {
      kind: "class",
      name: "Button",
      fullName: "Metanui.Spike.Builders.Core.Button",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: Button,
      base: () => ElementWidget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is Button => v instanceof Button,
    });
  }

  text(value: string): Button {
    this._text = value;
    this._textBinding = null;

    return this;
  }

  bindTextSourceFormat<T>(source: IReadable<T>, format: (arg: T) => string): Button {
    this._textBinding = () => format(source.value);

    return this;
  }

  bindTextSource(source: IReadable<string>): Button {
    this._textBinding = () => source.value;

    return this;
  }

  bindTextRead(read: () => string): Button {
    this._textBinding = read;

    return this;
  }

  bindText<T>(source: IReadable<T>, format: (arg: T) => string): Button;
  bindText(source: IReadable<string>): Button;
  bindText(read: () => string): Button;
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

  disabled(disabled: boolean = true): Button {
    this._disabled = disabled;
    this._disabledBinding = null;

    return this;
  }

  bindDisabledSource(source: IReadable<boolean>): Button {
    this._disabledBinding = () => source.value;

    return this;
  }

  bindDisabledRead(read: () => boolean): Button {
    this._disabledBinding = read;

    return this;
  }

  bindDisabled(source: IReadable<boolean>): Button;
  bindDisabled(read: () => boolean): Button;
  bindDisabled(...args: unknown[]): Button {
    if (args.length === 1 && isType(args[0], IReadable$runtimeType)) {
      return this.bindDisabledSource(args[0] as IReadable<boolean>);
    }

    if (args.length === 1 && typeof args[0] === "function") {
      return this.bindDisabledRead(args[0] as () => boolean);
    }

    throw new Error("No matching overload for bindDisabled");
  }

  onClick(handler: () => void): Button {
    this._onClick = handler;

    return this;
  }

  override mount(context: MountContext): void {
    const element = context.renderer.createButton(this._text, this._disabled);

    if (this._textBinding != null) {
      const readText = this._textBinding;
      fused(() => context.renderer.setButtonText(element, readText()));
    }

    if (this._disabledBinding != null) {
      const readDisabled = this._disabledBinding;
      fused(() => context.renderer.setButtonDisabled(element, readDisabled()));
    }

    if (this._onClick != null) {
      context.renderer.onButtonClick(element, this._onClick);
    }

    this.finishMount(context, element);
  }
}
