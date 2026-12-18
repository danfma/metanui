import type { ClassType } from "metano-runtime";
import { fused } from "./bindings.js";
import { ElementStyle } from "./element-style.js";
import { InitialVisibility } from "./initial-visibility.js";
import type { MountContext } from "./mount-context.js";
import { Widget } from "./widget.js";

let ElementWidget$rt: ClassType<ElementWidget> | undefined;

export abstract class ElementWidget extends Widget {
  declare private _style: ElementStyle | null;
  declare private _mountHook: ((obj: Object) => void) | null;
  declare private _initialVisibility: InitialVisibility;
  declare private _visibleBinding: (() => boolean) | null;

  constructor() {
    super();
    this._style = null;
    this._mountHook = null;
    this._initialVisibility = InitialVisibility.Default;
    this._visibleBinding = null;
  }

  static override get $runtimeType(): ClassType<ElementWidget> {
    return (ElementWidget$rt ??= {
      kind: "class",
      name: "ElementWidget",
      fullName: "Metanui.Ui.ElementWidget",
      namespace: "Metanui.Ui",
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
    const previous = this._mountHook;
    this._mountHook = previous == null ? hook : (native: Object) => {
      previous(native);
      hook(native);
    };
  }

  /** @internal */
  ensureStyle(): ElementStyle {
    return this._style ??= new ElementStyle();
  }

  /** @internal */
  setInitialVisible(visible: boolean): void {
    this._initialVisibility = visible ? InitialVisibility.Visible : InitialVisibility.Hidden;
    this._visibleBinding = null;
  }

  /** @internal */
  setVisibleBinding(read: () => boolean): void {
    this._visibleBinding = read;
  }

  protected finishMount(context: MountContext, nativeElement: Object): void {
    if (this._style != null) {
      context.renderer.applyLayout(nativeElement, this._style);
    }

    const read = this._visibleBinding;

    if (read != null) {
      fused(() => context.renderer.setVisible(nativeElement, read()));
    } else if (this._initialVisibility !== InitialVisibility.Default) {
      context.renderer.setVisible(nativeElement, this._initialVisibility === InitialVisibility.Visible);
    }

    const mountHook = this._mountHook;

    if (mountHook != null) {
      mountHook(nativeElement);
    }

    context.insert(nativeElement);
  }
}
