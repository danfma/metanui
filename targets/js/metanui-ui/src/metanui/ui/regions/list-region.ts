import type { IReadOnlyList } from "metano-runtime/system/collections";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { fused } from "../bindings.js";
import type { IWidgetRenderer } from "../i-widget-renderer.js";
import { MountContext } from "../mount-context.js";
import type { Widget } from "../widget.js";
import { ListItem } from "./list-item.js";
import { Region } from "./region.js";

export class ListRegion extends Region {
  declare private _first: ListItem | null;
  declare private _last: ListItem | null;
  declare private _arranged: IReadOnlyList<ListItem> | null;
  declare private readonly _end: Object;

  constructor(renderer: IWidgetRenderer, parent: Object, end: Object) {
    super(renderer, parent);
    this._first = null;
    this._last = null;
    this._arranged = null;
    this._end = end;
  }

  /** @internal */
  override get firstNode(): Object | null {
    return this._first == null ? this._end : this._first.firstNode;
  }

  /** @internal */
  override moveBefore(anchor: Object | null): void {
    for (let item: ListItem | null = this._first; item != null; item = item.next) {
      item.moveBefore(anchor);
    }
    this.renderer.insert(this.parent, this._end, anchor);
  }

  /** @internal */
  unlink(item: ListItem): void {
    if (!item.linked) {
      return;
    }

    if (item.previous == null) {
      this._first = item.next;
    } else {
      item.previous.next = item.next;
    }

    if (item.next == null) {
      this._last = item.previous;
    } else {
      item.next.previous = item.previous;
    }

    item.previous = null;
    item.next = null;
    item.linked = false;
  }

  private renderItem<T>(renderItem: (arg: T) => Widget, value: T): ListItem {
    const item = new ListItem(this.renderer, this.parent, this.renderer.createAnchor(), this);
    this.renderer.insert(this.parent, item.end!, this._end);
    Reactivity.onCleanup(item.discard.bind(item));
    renderItem(value).mount(new MountContext(this.renderer, this.parent, item.end, item));

    return item;
  }

  private arrange(items: IReadOnlyList<ListItem>): void {
    if ((items === this._arranged)) {
      return;
    }

    this._arranged = items;
    let next = null as ListItem | null;
    let inNewTail = true;
    for (let index = (items.count - 1) | 0; index >= 0; index--) {
      const item = items.get(index);
      inNewTail = inNewTail && !item.linked;

      if (inNewTail) {
        this.linkBefore(item, next);
      } else if (ListRegion.isOutOfPlace(item, next)) {
        item.moveBefore(next == null ? this._end : next!.firstNode);
        this.unlink(item);
        this.linkBefore(item, next);
      }

      next = item;
    }
  }

  private linkBefore(item: ListItem, next: ListItem | null): void {
    const previous = next == null ? this._last : next.previous;
    item.previous = previous;
    item.next = next;
    item.linked = true;

    if (previous == null) {
      this._first = item;
    } else {
      previous.next = item;
    }

    if (next == null) {
      this._last = item;
    } else {
      next.previous = item;
    }
  }

  private removeEnd(): void {
    this.renderer.remove(this.parent, this._end);
  }

  /** @internal */
  static start<T, TKey extends {}>(context: MountContext, items: () => IReadOnlyList<T>, key: (arg: T) => TKey, renderItem: (arg: T) => Widget): void {
    const renderer = context.renderer;
    const anchor = renderer.createAnchor();
    const list = new ListRegion(renderer, context.parent, anchor);
    context.insertRegion(list, anchor);
    Reactivity.onCleanup(list.removeEnd.bind(list));
    const mapped = Reactivity.mapSourceKeyMap<T, TKey, ListItem>(items, key, (item: T) => list.renderItem(renderItem, item));
    fused(() => list.arrange(mapped()));
  }

  private static isOutOfPlace(item: ListItem, next: ListItem | null): boolean {
    return !item.linked || item.next !== next;
  }
}
