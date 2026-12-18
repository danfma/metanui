import { isType, type ClassType } from "metano-runtime";
import { IReadable$runtimeType, Signal, type IReadable } from "metanui-reactive/metanui/reactive";
import { fused } from "./bindings.js";
import { ElementWidget } from "./element-widget.js";
import type { MountContext } from "./mount-context.js";

let Checkbox$rt: ClassType<Checkbox> | undefined;

export class Checkbox extends ElementWidget {
  declare private readonly _label: string;
  declare private _checked: boolean;
  declare private _checkedBinding: (() => boolean) | null;
  declare private _onChanged: ((obj: boolean) => void) | null;

  constructor(label: string = "") {
    super();
    this._label = label;
    this._checked = false;
    this._checkedBinding = null;
    this._onChanged = null;
  }

  static override get $runtimeType(): ClassType<Checkbox> {
    return (Checkbox$rt ??= {
      kind: "class",
      name: "Checkbox",
      fullName: "Metanui.Ui.Checkbox",
      namespace: "Metanui.Ui",
      ctor: Checkbox,
      base: () => ElementWidget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is Checkbox => v instanceof Checkbox,
    });
  }

  checked(isChecked: boolean): Checkbox {
    this._checked = isChecked;
    this._checkedBinding = null;

    return this;
  }

  bindCheckedSignal(signal: Signal<boolean>): Checkbox {
    this._checkedBinding = () => signal.value;
    this._onChanged = (isChecked: boolean) => signal.value = isChecked;

    return this;
  }

  bindCheckedSource(source: IReadable<boolean>): Checkbox {
    this._checkedBinding = () => source.value;

    return this;
  }

  bindChecked(signal: Signal<boolean>): Checkbox;
  bindChecked(source: IReadable<boolean>): Checkbox;
  bindChecked(...args: unknown[]): Checkbox {
    if (args.length === 1 && args[0] instanceof Signal) {
      return this.bindCheckedSignal(args[0] as Signal<boolean>);
    }

    if (args.length === 1 && isType(args[0], IReadable$runtimeType)) {
      return this.bindCheckedSource(args[0] as IReadable<boolean>);
    }

    throw new Error("No matching overload for bindChecked");
  }

  onChanged(handler: (obj: boolean) => void): Checkbox {
    this._onChanged = handler;

    return this;
  }

  override mount(context: MountContext): void {
    const element = context.renderer.createCheckbox(this._label, this._checked);
    const readChecked = this._checkedBinding;

    if (readChecked != null) {
      fused(() => context.renderer.setCheckboxChecked(element, readChecked()));
    }

    const onChanged = this._onChanged;

    if (onChanged != null) {
      context.renderer.onCheckboxChanged(element, onChanged);
    }

    this.finishMount(context, element);
  }
}
