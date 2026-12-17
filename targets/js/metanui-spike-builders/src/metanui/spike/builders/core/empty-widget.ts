import type { ClassType } from "metano-runtime";
import type { MountContext } from "./mount-context.js";
import { Widget } from "./widget.js";

let EmptyWidget$rt: ClassType<EmptyWidget> | undefined;

export class EmptyWidget extends Widget {
  /** @internal */
  static readonly instance = /* @__PURE__ */ new EmptyWidget() as EmptyWidget;

  private constructor() {
    super();
  }

  static override get $runtimeType(): ClassType<EmptyWidget> {
    return (EmptyWidget$rt ??= {
      kind: "class",
      name: "EmptyWidget",
      fullName: "Metanui.Spike.Builders.Core.EmptyWidget",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: EmptyWidget as never,
      base: () => Widget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is EmptyWidget => v instanceof EmptyWidget,
    });
  }

  override mount(context: MountContext): void {
  }
}
