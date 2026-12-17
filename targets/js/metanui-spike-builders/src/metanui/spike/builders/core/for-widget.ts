import type { IReadOnlyList } from "metano-runtime/system/collections";
import type { ClassType } from "metano-runtime";
import { ListRegion } from "./list-region.js";
import type { MountContext } from "./mount-context.js";
import { Widget } from "./widget.js";

let ForWidget$rt: ClassType<ForWidget<unknown, {}>> | undefined;

export class ForWidget<T, TKey extends {}> extends Widget {
  declare private readonly _items: () => IReadOnlyList<T>;
  declare private readonly _key: (arg: T) => TKey;
  declare private readonly _item: (arg: T) => Widget;

  constructor(items: () => IReadOnlyList<T>, key: (arg: T) => TKey, item: (arg: T) => Widget) {
    super();
    this._items = items;
    this._key = key;
    this._item = item;
  }

  static override get $runtimeType(): ClassType<ForWidget<unknown, {}>> {
    return (ForWidget$rt ??= {
      kind: "class",
      name: "ForWidget`2",
      fullName: "Metanui.Spike.Builders.Core.ForWidget`2",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: ForWidget,
      base: () => Widget.$runtimeType,
      interfaces: [],
      typeParameters: ["T", "TKey"],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is ForWidget<unknown, {}> => v instanceof ForWidget,
    });
  }

  override mount(context: MountContext): void {
    ListRegion.start(context, this._items, this._key, this._item);
  }
}
