import type { IReadOnlyList } from "metano-runtime/system/collections";
import { isType } from "metano-runtime";
import { IReadable$runtimeType, type IReadable } from "metanui-reactive/metanui/reactive";
import { EmptyWidget } from "./regions/empty-widget.js";
import { ForWidget } from "./regions/for-widget.js";
import { GroupWidget } from "./regions/group-widget.js";
import { ShowWidget } from "./regions/show-widget.js";
import type { Widget } from "./widget.js";

export function empty(): Widget {
  return EmptyWidget.instance;
}

export function group(...children: Widget[]): Widget {
  return new GroupWidget(children);
}

export function showWhenThenOtherwise(when: () => boolean, then: () => Widget, otherwise: (() => Widget) | null = null): Widget {
  return new ShowWidget(when, then, otherwise);
}

export function showSourceThenOtherwise(source: IReadable<boolean>, then: () => Widget, otherwise: (() => Widget) | null = null): Widget {
  return new ShowWidget(() => source.value, then, otherwise);
}

export function show(when: () => boolean, then: () => Widget, otherwise: (() => Widget) | null): Widget;
export function show(source: IReadable<boolean>, then: () => Widget, otherwise: (() => Widget) | null): Widget;
export function show(...args: unknown[]): Widget {
  if (args.length >= 2 && args.length <= 3 && typeof args[0] === "function" && typeof args[1] === "function" && (args[2] === undefined || args[2] === null || typeof args[2] === "function")) {
    return showWhenThenOtherwise(args[0] as () => boolean, args[1] as () => Widget, args[2] as (() => Widget) | null);
  }

  if (args.length >= 2 && args.length <= 3 && isType(args[0], IReadable$runtimeType) && typeof args[1] === "function" && (args[2] === undefined || args[2] === null || typeof args[2] === "function")) {
    return showSourceThenOtherwise(args[0] as IReadable<boolean>, args[1] as () => Widget, args[2] as (() => Widget) | null);
  }

  throw new Error("No matching overload for show");
}

export function for_SourceKeyItem<T, TKey extends {}>(source: IReadable<IReadOnlyList<T>>, key: (arg: T) => TKey, item: (arg: T) => Widget): Widget {
  return new ForWidget(() => source.value, key, item);
}

export function for_ItemsKeyItem<T, TKey extends {}>(items: () => IReadOnlyList<T>, key: (arg: T) => TKey, item: (arg: T) => Widget): Widget {
  return new ForWidget(items, key, item);
}

export function for_SourceItem<T extends {}>(source: IReadable<IReadOnlyList<T>>, item: (arg: T) => Widget): Widget {
  return new ForWidget(() => source.value, (entry: T) => entry, item);
}

export function for_ItemsItem<T extends {}>(items: () => IReadOnlyList<T>, item: (arg: T) => Widget): Widget {
  return new ForWidget(items, (entry: T) => entry, item);
}

export function for_<T, TKey extends {}>(source: IReadable<IReadOnlyList<T>>, key: (arg: T) => TKey, item: (arg: T) => Widget): Widget;
export function for_<T, TKey extends {}>(items: () => IReadOnlyList<T>, key: (arg: T) => TKey, item: (arg: T) => Widget): Widget;
export function for_<T extends {}>(source: IReadable<IReadOnlyList<T>>, item: (arg: T) => Widget): Widget;
export function for_<T extends {}>(items: () => IReadOnlyList<T>, item: (arg: T) => Widget): Widget;
export function for_(...args: unknown[]): any {
  if (args.length === 3 && isType(args[0], IReadable$runtimeType) && typeof args[1] === "function" && typeof args[2] === "function") {
    return for_SourceKeyItem(args[0] as any, args[1] as any, args[2] as any);
  }

  if (args.length === 3 && typeof args[0] === "function" && typeof args[1] === "function" && typeof args[2] === "function") {
    return for_ItemsKeyItem(args[0] as any, args[1] as any, args[2] as any);
  }

  if (args.length === 2 && isType(args[0], IReadable$runtimeType) && typeof args[1] === "function") {
    return for_SourceItem(args[0] as any, args[1] as any);
  }

  if (args.length === 2 && typeof args[0] === "function" && typeof args[1] === "function") {
    return for_ItemsItem(args[0] as any, args[1] as any);
  }

  throw new Error("No matching overload for for_");
}
