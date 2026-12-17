import { isInt32, isType } from "metano-runtime";
import { IReadable$runtimeType, type IReadable } from "metanui-reactive/metanui/reactive";
import { Alignment } from "./alignment.js";
import { ElementWidget } from "./element-widget.js";

export function width<T extends ElementWidget>(widget: T, width: number): T {
  widget.style.width = width;

  return widget;
}

export function height<T extends ElementWidget>(widget: T, height: number): T {
  widget.style.height = height;

  return widget;
}

export function fill<T extends ElementWidget>(widget: T, fill: boolean = true): T {
  widget.style.fill = fill;

  return widget;
}

export function background<T extends ElementWidget>(widget: T, color: string): T {
  widget.style.background = color;

  return widget;
}

export function foreground<T extends ElementWidget>(widget: T, color: string): T {
  widget.style.foreground = color;

  return widget;
}

export function visible<T extends ElementWidget>(widget: T, visible: boolean): T {
  widget.initialVisible = visible;
  widget.visibleBinding = null;

  return widget;
}

export function row<T extends ElementWidget>(widget: T, row: number): T {
  widget.style.gridRow = row;

  return widget;
}

export function column<T extends ElementWidget>(widget: T, column: number): T {
  widget.style.gridColumn = column;

  return widget;
}

export function rowSpan<T extends ElementWidget>(widget: T, span: number): T {
  widget.style.gridRowSpan = span;

  return widget;
}

export function columnSpan<T extends ElementWidget>(widget: T, span: number): T {
  widget.style.gridColumnSpan = span;

  return widget;
}

export function alignStart<T extends ElementWidget>(widget: T): T {
  widget.style.alignItems = Alignment.Start;

  return widget;
}

export function alignCenter<T extends ElementWidget>(widget: T): T {
  widget.style.alignItems = Alignment.Center;

  return widget;
}

export function alignEnd<T extends ElementWidget>(widget: T): T {
  widget.style.alignItems = Alignment.End;

  return widget;
}

export function alignStretch<T extends ElementWidget>(widget: T): T {
  widget.style.alignItems = Alignment.Stretch;

  return widget;
}

export function paddingVerticalHorizontal<T extends ElementWidget>(widget: T, vertical: number, horizontal: number): T {
  widget.style.paddingTop = vertical;
  widget.style.paddingBottom = vertical;
  widget.style.paddingRight = horizontal;
  widget.style.paddingLeft = horizontal;

  return widget;
}

export function paddingAll<T extends ElementWidget>(widget: T, all: number): T {
  widget.style.paddingTop = all;
  widget.style.paddingRight = all;
  widget.style.paddingBottom = all;
  widget.style.paddingLeft = all;

  return widget;
}

export function padding<T extends ElementWidget>(widget: T, vertical: number, horizontal: number): T;
export function padding<T extends ElementWidget>(widget: T, all: number): T;
export function padding(...args: unknown[]): any {
  if (args.length === 3 && args[0] instanceof ElementWidget && isInt32(args[1]) && isInt32(args[2])) {
    return paddingVerticalHorizontal(args[0] as any, args[1] as any, args[2] as any);
  }

  if (args.length === 2 && args[0] instanceof ElementWidget && isInt32(args[1])) {
    return paddingAll(args[0] as any, args[1] as any);
  }

  throw new Error("No matching overload for padding");
}

export function marginVerticalHorizontal<T extends ElementWidget>(widget: T, vertical: number, horizontal: number): T {
  widget.style.marginTop = vertical;
  widget.style.marginBottom = vertical;
  widget.style.marginRight = horizontal;
  widget.style.marginLeft = horizontal;

  return widget;
}

export function marginAll<T extends ElementWidget>(widget: T, all: number): T {
  widget.style.marginTop = all;
  widget.style.marginRight = all;
  widget.style.marginBottom = all;
  widget.style.marginLeft = all;

  return widget;
}

export function margin<T extends ElementWidget>(widget: T, vertical: number, horizontal: number): T;
export function margin<T extends ElementWidget>(widget: T, all: number): T;
export function margin(...args: unknown[]): any {
  if (args.length === 3 && args[0] instanceof ElementWidget && isInt32(args[1]) && isInt32(args[2])) {
    return marginVerticalHorizontal(args[0] as any, args[1] as any, args[2] as any);
  }

  if (args.length === 2 && args[0] instanceof ElementWidget && isInt32(args[1])) {
    return marginAll(args[0] as any, args[1] as any);
  }

  throw new Error("No matching overload for margin");
}

export function bindVisibleSource<T extends ElementWidget>(widget: T, source: IReadable<boolean>): T {
  widget.visibleBinding = () => source.value;

  return widget;
}

export function bindVisibleRead<T extends ElementWidget>(widget: T, read: () => boolean): T {
  widget.visibleBinding = read;

  return widget;
}

export function bindVisible<T extends ElementWidget>(widget: T, source: IReadable<boolean>): T;
export function bindVisible<T extends ElementWidget>(widget: T, read: () => boolean): T;
export function bindVisible(...args: unknown[]): any {
  if (args.length === 2 && args[0] instanceof ElementWidget && isType(args[1], IReadable$runtimeType)) {
    return bindVisibleSource(args[0] as any, args[1] as any);
  }

  if (args.length === 2 && args[0] instanceof ElementWidget && typeof args[1] === "function") {
    return bindVisibleRead(args[0] as any, args[1] as any);
  }

  throw new Error("No matching overload for bindVisible");
}
