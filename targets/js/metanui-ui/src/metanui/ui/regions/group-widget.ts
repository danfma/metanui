import type { ClassType } from "metano-runtime";
import type { MountContext } from "../mount-context.js";
import { Widget } from "../widget.js";

let GroupWidget$rt: ClassType<GroupWidget> | undefined;

export class GroupWidget extends Widget {
  declare private readonly _children: Widget[];

  constructor(children: Widget[]) {
    super();
    this._children = children;
  }

  static override get $runtimeType(): ClassType<GroupWidget> {
    return (GroupWidget$rt ??= {
      kind: "class",
      name: "GroupWidget",
      fullName: "Metanui.Ui.Regions.GroupWidget",
      namespace: "Metanui.Ui.Regions",
      ctor: GroupWidget,
      base: () => Widget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is GroupWidget => v instanceof GroupWidget,
    });
  }

  override mount(context: MountContext): void {
    for (const child of this._children) {
      child.mount(context);
    }
  }
}
