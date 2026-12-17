import type { ClassType } from "metano-runtime";
import type { Fragment } from "./fragment.js";
import type { IWidgetRenderer } from "./i-widget-renderer.js";
import type { Region } from "./region.js";

let MountContext$rt: ClassType<MountContext> | undefined;

export class MountContext {
  declare readonly renderer: IWidgetRenderer;

  /** @internal */
  declare readonly parent: Object;

  /** @internal */
  declare readonly before: Object | null;

  /** @internal */
  declare readonly collector: Fragment | null;

  constructor(renderer: IWidgetRenderer, parent: Object, before: Object | null, collector: Fragment | null) {
    this.renderer = renderer;
    this.parent = parent;
    this.before = before;
    this.collector = collector;
  }

  static get $runtimeType(): ClassType<MountContext> {
    return (MountContext$rt ??= {
      kind: "class",
      name: "MountContext",
      fullName: "Metanui.Spike.Builders.Core.MountContext",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: MountContext,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is MountContext => v instanceof MountContext,
    });
  }

  forChild(childParent: Object): MountContext {
    return new MountContext(this.renderer, childParent, null, null);
  }

  /** @internal */
  forRegion(before: Object | null, collector: Fragment): MountContext {
    return new MountContext(this.renderer, this.parent, before, collector);
  }

  insert(node: Object): void {
    this.renderer.insert(this.parent, node, this.before);
    this.collector?.add(node);
  }

  /** @internal */
  insertRegion(region: Region, anchor: Object): void {
    this.renderer.insert(this.parent, anchor, this.before);
    this.collector?.add(region);
  }
}
