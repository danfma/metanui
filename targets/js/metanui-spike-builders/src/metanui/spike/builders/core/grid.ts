import type { ClassType } from "metano-runtime";
import { ElementWidget } from "./element-widget.js";
import type { MountContext } from "./mount-context.js";
import type { Widget } from "./widget.js";

let Grid$rt: ClassType<Grid> | undefined;

export class Grid extends ElementWidget {
  declare private _rows: string | null;
  declare private _columns: string | null;
  declare private _spacing: number;
  declare private _children: Widget[];

  constructor(rows: string | null = null, columns: string | null = null, spacing: number = 0) {
    super();
    this._rows = rows;
    this._columns = columns;
    this._spacing = spacing;
    this._children = [];
  }

  static override get $runtimeType(): ClassType<Grid> {
    return (Grid$rt ??= {
      kind: "class",
      name: "Grid",
      fullName: "Metanui.Spike.Builders.Core.Grid",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: Grid,
      base: () => ElementWidget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is Grid => v instanceof Grid,
    });
  }

  rows(rows: string): Grid {
    this._rows = rows;

    return this;
  }

  columns(columns: string): Grid {
    this._columns = columns;

    return this;
  }

  spacing(spacing: number): Grid {
    this._spacing = spacing;

    return this;
  }

  children(...children: Widget[]): Grid {
    this._children = children;

    return this;
  }

  override mount(context: MountContext): void {
    const element = context.renderer.createGrid(this._rows, this._columns, this._spacing);
    const childContext = context.forChild(element);
    for (const child of this._children) {
      child.mount(childContext);
    }
    this.finishMount(context, element);
  }
}
