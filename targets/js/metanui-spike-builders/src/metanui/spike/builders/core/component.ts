import type { ClassType } from "metano-runtime";
import type { MountContext } from "./mount-context.js";
import { Widget } from "./widget.js";

let Component$rt: ClassType<Component> | undefined;

export abstract class Component extends Widget {
  constructor() {
    super();
  }

  static override get $runtimeType(): ClassType<Component> {
    return (Component$rt ??= {
      kind: "class",
      name: "Component",
      fullName: "Metanui.Spike.Builders.Core.Component",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: Component,
      base: () => Widget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: true,
      isValueType: false,
      test: (v: unknown): v is Component => v instanceof Component,
    });
  }

  override mount(context: MountContext): void {
    this.build().mount(context);
  }

  protected abstract build(): Widget;
}
