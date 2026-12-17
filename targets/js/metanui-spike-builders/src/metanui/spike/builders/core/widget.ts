import type { ClassType } from "metano-runtime";
import type { MountContext } from "./mount-context.js";

let Widget$rt: ClassType<Widget> | undefined;

export abstract class Widget {
  static get $runtimeType(): ClassType<Widget> {
    return (Widget$rt ??= {
      kind: "class",
      name: "Widget",
      fullName: "Metanui.Spike.Builders.Core.Widget",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: Widget,
      interfaces: [],
      typeParameters: [],
      isAbstract: true,
      isValueType: false,
      test: (v: unknown): v is Widget => v instanceof Widget,
    });
  }

  abstract mount(context: MountContext): void;
}
