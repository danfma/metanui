import type { ClassType } from "metano-runtime";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { fused } from "./bindings.js";
import { Fragment } from "./fragment.js";
import type { IWidgetRenderer } from "./i-widget-renderer.js";
import type { MountContext } from "./mount-context.js";
import { Region } from "./region.js";
import { Widget } from "./widget.js";

class ShowWidget$ShowRegion extends Region {
  declare private _branch: Fragment | null;
  declare private readonly _end: Object;

  constructor(renderer: IWidgetRenderer, parent: Object, end: Object) {
    super(renderer, parent);
    this._branch = null;
    this._end = end;
  }

  /** @internal */
  override get firstNode(): Object | null {
    return this._branch?.firstNode ?? this._end;
  }

  /** @internal */
  override moveBefore(anchor: Object | null): void {
    this._branch?.moveBefore(anchor);
    this.renderer.insert(this.parent, this._end, anchor);
  }

  /** @internal */
  present(context: MountContext, branch: (() => Widget) | null): void {
    this._branch = null;

    if (branch != null) {
      Reactivity.rootVoid((_: () => void) => this.buildBranch(context, branch));
    }
  }

  /** @internal */
  removeEnd(): void {
    this.renderer.remove(this.parent, this._end);
  }

  private buildBranch(context: MountContext, branch: () => Widget): void {
    const fragment = new Fragment(this.renderer, this.parent, null);
    this._branch = fragment;
    Reactivity.onCleanup(fragment.remove.bind(fragment));
    branch().mount(context.forRegion(this._end, fragment));
  }
}

let ShowWidget$rt: ClassType<ShowWidget> | undefined;

export class ShowWidget extends Widget {
  declare private readonly _when: () => boolean;
  declare private readonly _then: () => Widget;
  declare private readonly _otherwise: (() => Widget) | null;

  constructor(when: () => boolean, then: () => Widget, otherwise: (() => Widget) | null) {
    super();
    this._when = when;
    this._then = then;
    this._otherwise = otherwise;
  }

  static override get $runtimeType(): ClassType<ShowWidget> {
    return (ShowWidget$rt ??= {
      kind: "class",
      name: "ShowWidget",
      fullName: "Metanui.Spike.Builders.Core.ShowWidget",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: ShowWidget,
      base: () => Widget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is ShowWidget => v instanceof ShowWidget,
    });
  }

  override mount(context: MountContext): void {
    const anchor = context.renderer.createAnchor();
    const region = new ShowWidget$ShowRegion(context.renderer, context.parent, anchor);
    const condition = Reactivity.computed(this._when);
    context.insertRegion(region, anchor);
    Reactivity.onCleanup(region.removeEnd.bind(region));
    fused(() => region.present(context, condition.value ? this._then : this._otherwise));
  }
}
