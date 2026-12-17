import type { IDisposable } from "metano-runtime";
import { ManualFlushScheduler, Reactivity } from "metanui-reactive/metanui/reactive";
import { WidgetApp } from "../core/widget-app.js";
import type { Widget } from "../core/widget.js";
import { DomWidgetRenderer } from "./dom-widget-renderer.js";
import { MicrotaskScheduler } from "./microtask-scheduler.js";

export class WebApp {
  private constructor() { }

  static mount(root: Widget, container: HTMLElement): IDisposable {
    if (Reactivity.scheduler instanceof ManualFlushScheduler) {
      Reactivity.useScheduler(new MicrotaskScheduler());
    }

    return WidgetApp.mount(root, container, new DomWidgetRenderer());
  }
}
