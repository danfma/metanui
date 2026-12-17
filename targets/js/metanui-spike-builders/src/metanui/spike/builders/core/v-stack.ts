import type { ClassType } from "metano-runtime";
import { ElementWidget } from "./element-widget.js";
import type { MountContext } from "./mount-context.js";
import type { Widget } from "./widget.js";

let VStack$rt: ClassType<VStack> | undefined;

export class VStack extends ElementWidget {
  declare private _spacing: number;
  declare private _children: Widget[];

  constructor(spacing: number = 0) {
    super();
    this._spacing = spacing;
    this._children = [];
  }

  static override get $runtimeType(): ClassType<VStack> {
    return (VStack$rt ??= {
      kind: "class",
      name: "VStack",
      fullName: "Metanui.Spike.Builders.Core.VStack",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: VStack,
      base: () => ElementWidget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is VStack => v instanceof VStack,
    });
  }

  spacing(spacing: number): VStack {
    this._spacing = spacing;

    return this;
  }

  children(...children: Widget[]): VStack {
    this._children = children;

    return this;
  }

  override mount(context: MountContext): void {
    const element = context.renderer.createStack(true, this._spacing);
    const childContext = context.forChild(element);
    for (const child of this._children) {
      child.mount(childContext);
    }
    this.finishMount(context, element);
  }
}
