import type { IWidgetRenderer } from "../i-widget-renderer.js";
import { Fragment } from "./fragment.js";
import type { ListRegion } from "./list-region.js";

export class ListItem extends Fragment {
  /** @internal */
  declare previous: ListItem | null;

  /** @internal */
  declare next: ListItem | null;

  /** @internal */
  declare linked: boolean;

  declare private readonly _list: ListRegion;

  constructor(renderer: IWidgetRenderer, parent: Object, end: Object, list: ListRegion) {
    super(renderer, parent, end);
    this.previous = null;
    this.next = null;
    this.linked = false;
    this._list = list;
  }

  /** @internal */
  discard(): void {
    this._list.unlink(this);
    this.remove();
  }
}
