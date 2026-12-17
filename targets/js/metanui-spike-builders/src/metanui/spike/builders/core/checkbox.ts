import type { ClassType } from "metano-runtime";
import type { Signal } from "metanui-reactive/metanui/reactive";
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
      fullName: "Metanui.Spike.Builders.Core.Checkbox",
      namespace: "Metanui.Spike.Builders.Core",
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

  bindChecked(signal: Signal<boolean>): Checkbox {
    this._checkedBinding = () => signal.value;
    this._onChanged = (isChecked: boolean) => signal.value = isChecked;

    return this;
  }

  onChanged(handler: (obj: boolean) => void): Checkbox {
    this._onChanged = handler;

    return this;
  }

  override mount(context: MountContext): void {
    const element = context.renderer.createCheckbox(this._label, this._checked);

    if (this._checkedBinding != null) {
      const readChecked = this._checkedBinding;
      fused(() => context.renderer.setCheckboxChecked(element, readChecked()));
    }

    if (this._onChanged != null) {
      context.renderer.onCheckboxChanged(element, this._onChanged);
    }

    this.finishMount(context, element);
  }
}
