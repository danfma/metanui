import { isType, type ClassType } from "metano-runtime";
import { IReadable$runtimeType, Signal, type IReadable } from "metanui-reactive/metanui/reactive";
import { fused } from "./bindings.js";
import { ElementWidget } from "./element-widget.js";
import type { MountContext } from "./mount-context.js";

let TextInput$rt: ClassType<TextInput> | undefined;

export class TextInput extends ElementWidget {
  declare private _placeholder: string;
  declare private _value: string;
  declare private _valueBinding: (() => string) | null;
  declare private _onInput: ((obj: string) => void) | null;
  declare private _disabled: boolean;
  declare private _disabledBinding: (() => boolean) | null;

  constructor(placeholder: string = "") {
    super();
    this._placeholder = placeholder;
    this._value = "";
    this._valueBinding = null;
    this._onInput = null;
    this._disabled = false;
    this._disabledBinding = null;
  }

  static override get $runtimeType(): ClassType<TextInput> {
    return (TextInput$rt ??= {
      kind: "class",
      name: "TextInput",
      fullName: "Metanui.Spike.Builders.Core.TextInput",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: TextInput,
      base: () => ElementWidget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is TextInput => v instanceof TextInput,
    });
  }

  placeholder(placeholder: string): TextInput {
    this._placeholder = placeholder;

    return this;
  }

  value(value: string): TextInput {
    this._value = value;
    this._valueBinding = null;

    return this;
  }

  bindValueSignal(signal: Signal<string>): TextInput {
    this._valueBinding = () => signal.value;
    this._onInput = (value: string) => signal.value = value;

    return this;
  }

  bindValueSource(source: IReadable<string>): TextInput {
    this._valueBinding = () => source.value;

    return this;
  }

  bindValue(signal: Signal<string>): TextInput;
  bindValue(source: IReadable<string>): TextInput;
  bindValue(...args: unknown[]): TextInput {
    if (args.length === 1 && args[0] instanceof Signal) {
      return this.bindValueSignal(args[0] as Signal<string>);
    }

    if (args.length === 1 && isType(args[0], IReadable$runtimeType)) {
      return this.bindValueSource(args[0] as IReadable<string>);
    }

    throw new Error("No matching overload for bindValue");
  }

  onInput(handler: (obj: string) => void): TextInput {
    this._onInput = handler;

    return this;
  }

  disabled(disabled: boolean = true): TextInput {
    this._disabled = disabled;
    this._disabledBinding = null;

    return this;
  }

  bindDisabled(source: IReadable<boolean>): TextInput {
    this._disabledBinding = () => source.value;

    return this;
  }

  override mount(context: MountContext): void {
    const element = context.renderer.createTextInput(this._placeholder, this._value, this._disabled);

    if (this._valueBinding != null) {
      const readValue = this._valueBinding;
      fused(() => context.renderer.setTextInputValue(element, readValue()));
    }

    if (this._disabledBinding != null) {
      const readDisabled = this._disabledBinding;
      fused(() => context.renderer.setTextInputDisabled(element, readDisabled()));
    }

    if (this._onInput != null) {
      context.renderer.onTextInput(element, this._onInput);
    }

    this.finishMount(context, element);
  }
}
