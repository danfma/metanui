import { List, throwModified } from "metano-runtime/system/collections";
import { throwError, type ClassType } from "metano-runtime";
import { InvalidOperationException } from "metano-runtime/system/exceptions/invalid-operation-exception";
import { fused } from "./bindings.js";
import { ElementStyle } from "./element-style.js";
import type { MountContext } from "./mount-context.js";
import { Widget } from "./widget.js";

let ElementWidget$rt: ClassType<ElementWidget> | undefined;

export abstract class ElementWidget extends Widget {
  declare private _mountHooks: List<(obj: Object) => void> | null;

  /** @internal */
  declare readonly style: ElementStyle;

  /** @internal */
  declare initialVisible: boolean | null;

  /** @internal */
  declare visibleBinding: (() => boolean) | null;

  constructor() {
    super();
    this._mountHooks = null;
    this.style = new ElementStyle();
    this.initialVisible = null;
    this.visibleBinding = null;
  }

  static override get $runtimeType(): ClassType<ElementWidget> {
    return (ElementWidget$rt ??= {
      kind: "class",
      name: "ElementWidget",
      fullName: "Metanui.Spike.Builders.Core.ElementWidget",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: ElementWidget,
      base: () => Widget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: true,
      isValueType: false,
      test: (v: unknown): v is ElementWidget => v instanceof ElementWidget,
    });
  }

  addMountHook(hook: (obj: Object) => void): void {
    this._mountHooks ??= List.of<(obj: Object) => void>([]);
    this._mountHooks.add(hook);
  }

  protected finishMount(context: MountContext, nativeElement: Object): void {
    context.renderer.applyLayout(nativeElement, this.style);

    if (this.visibleBinding != null) {
      const read = this.visibleBinding;
      fused(() => context.renderer.setVisible(nativeElement, read()));
    } else if (this.initialVisible != null) {
      context.renderer.setVisible(nativeElement, this.initialVisible ?? throwError(new InvalidOperationException("Nullable object must have a value.")));
    }

    if (this._mountHooks != null) {
      {
        const $c = typeof __METANO_CHECKS__ === "undefined" || __METANO_CHECKS__;
        const $l = this._mountHooks;
        const $a = $l._items;
        const $n = $a.length;
        const $v = $c ? $l._version : 0;
        for (let $i = 0; ; $i++) {
          if ($c && ($l._version !== $v || $a.length !== $n)) throwModified();
          if ($i === $n) break;
          const hook = $a[$i]!;
          hook(nativeElement);
        }
      }
    }

    context.insert(nativeElement);
  }
}
