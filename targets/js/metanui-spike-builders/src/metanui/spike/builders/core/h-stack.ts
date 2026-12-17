import type { ClassType } from "metano-runtime";
import { ElementWidget } from "./element-widget.js";
import type { MountContext } from "./mount-context.js";
import type { Widget } from "./widget.js";

let HStack$rt: ClassType<HStack> | undefined;

export class HStack extends ElementWidget {
  declare private _spacing: number;
  declare private _children: Widget[];

  constructor(spacing: number = 0) {
    super();
    this._spacing = spacing;
    this._children = [];
  }

  static override get $runtimeType(): ClassType<HStack> {
    return (HStack$rt ??= {
      kind: "class",
      name: "HStack",
      fullName: "Metanui.Spike.Builders.Core.HStack",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: HStack,
      base: () => ElementWidget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is HStack => v instanceof HStack,
    });
  }

  spacing(spacing: number): HStack {
    this._spacing = spacing;

    return this;
  }

  children(...children: Widget[]): HStack {
    this._children = children;

    return this;
  }

  override mount(context: MountContext): void {
    const element = context.renderer.createStack(false, this._spacing);
    const childContext = context.forChild(element);
    for (const child of this._children) {
      child.mount(childContext);
    }
    this.finishMount(context, element);
  }
}
