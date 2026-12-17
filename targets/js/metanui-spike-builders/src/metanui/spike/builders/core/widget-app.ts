import { IDisposable$runtimeType, disposeResource, type ClassType, type IDisposable } from "metano-runtime";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { Fragment } from "./fragment.js";
import type { IWidgetRenderer } from "./i-widget-renderer.js";
import { MountContext } from "./mount-context.js";
import type { Widget } from "./widget.js";

let WidgetApp$rt: ClassType<WidgetApp> | undefined;

export class WidgetApp implements IDisposable {
  declare private readonly _disposeRoot: () => void;

  constructor(disposeRoot: () => void) {
    this._disposeRoot = disposeRoot;
  }

  static get $runtimeType(): ClassType<WidgetApp> {
    return (WidgetApp$rt ??= {
      kind: "class",
      name: "WidgetApp",
      fullName: "Metanui.Spike.Builders.Core.WidgetApp",
      namespace: "Metanui.Spike.Builders.Core",
      ctor: WidgetApp,
      interfaces: [
        () => IDisposable$runtimeType,
      ],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is WidgetApp => v instanceof WidgetApp,
    });
  }

  static mount(root: Widget, container: Object, renderer: IWidgetRenderer): IDisposable {
    return Reactivity.rootBody<IDisposable>((disposeRoot: () => void) => {
      const app = new WidgetApp(disposeRoot);
      const topLevel = new Fragment(renderer, container, null);
      Reactivity.onCleanup(topLevel.remove.bind(topLevel));
      try {
        root.mount(new MountContext(renderer, container, null, topLevel));
      } catch (_err) {
        WidgetApp.disposeAfterFailedMount(app);
        throw _err;
      }

      return app;
    });
  }

  dispose(): void {
    this._disposeRoot();
  }

  private static disposeAfterFailedMount(app: WidgetApp): void {
    try {
      app.dispose();
    } catch {
    }
  }

  [Symbol.dispose](): void {
    disposeResource(this, this.dispose);
  }
}
