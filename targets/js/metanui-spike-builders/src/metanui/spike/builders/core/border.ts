import type { ClassType } from "metano-runtime";
import { ElementWidget } from "./element-widget.js";
import type { MountContext } from "./mount-context.js";
import type { Widget } from "./widget.js";

let Border$rt: ClassType<Border> | undefined;

export class Border extends ElementWidget {
  declare private _child: Widget | null;
  declare private _borderWidth: number;
  declare private _borderColor: string | null;
  declare private _cornerRadius: number;

  constructor() {
    super();
    this._child = null;
    this._borderWidth = 0;
    this._borderColor = null;
    this._cornerRadius = 0;
  }

  static override get $runtimeType(): ClassType<Border> {
    return (Border$rt ??= {
      kind: "class",
      name: "Border",
      fullName: "Metanui.Spike.Builders.Core.Border",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: Border,
      base: () => ElementWidget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      create: () => new Border(),
      test: (v: unknown): v is Border => v instanceof Border,
    });
  }

  child(child: Widget): Border {
    this._child = child;

    return this;
  }

  borderWidth(width: number): Border {
    this._borderWidth = width;

    return this;
  }

  borderColor(color: string): Border {
    this._borderColor = color;

    return this;
  }

  cornerRadius(radius: number): Border {
    this._cornerRadius = radius;

    return this;
  }

  override mount(context: MountContext): void {
    const element = context.renderer.createBorder(this._borderWidth, this._borderColor, this._cornerRadius);

    if (this._child != null) {
      this._child.mount(context.forChild(element));
    }

    this.finishMount(context, element);
  }
}
