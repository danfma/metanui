import type { IDisposable } from "metano-runtime";
import { ManualFlushScheduler, Reactivity } from "metanui-reactive/metanui/reactive";
import { WidgetApp, type Widget } from "metanui-ui/metanui/ui";
import { DomWidgetRenderer } from "./dom-widget-renderer.js";
import { MicrotaskScheduler } from "./microtask-scheduler.js";

export class WebApp {
  private constructor() { }

  static mount(root: Widget, container: HTMLElement): IDisposable {
    WebApp.ensureMicrotaskScheduler();

    return WidgetApp.mount(root, container, new DomWidgetRenderer());
  }

  static ensureMicrotaskScheduler(): void {
    if (Reactivity.scheduler instanceof ManualFlushScheduler) {
      Reactivity.useScheduler(new MicrotaskScheduler());
    }
  }
}
