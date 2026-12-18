import type { IWidgetRenderer } from "../i-widget-renderer.js";

export abstract class Region {
  declare protected readonly renderer: IWidgetRenderer;
  declare protected readonly parent: Object;

  /** @internal */
  abstract readonly firstNode: Object | null;

  constructor(renderer: IWidgetRenderer, parent: Object) {
    this.renderer = renderer;
    this.parent = parent;
  }

  /** @internal */
  abstract moveBefore(anchor: Object | null): void;
}
