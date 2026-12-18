import type { ClassType, IDisposable } from "metano-runtime";
import { WidgetApp, type Widget } from "metanui-ui/metanui/ui";
import { FakeElement } from "./fake-element.js";
import { FakeWidgetRenderer } from "./fake-widget-renderer.js";

let FakeHost$rt: ClassType<FakeHost> | undefined;

export class FakeHost {
  declare readonly renderer: FakeWidgetRenderer;
  declare readonly container: FakeElement;

  constructor() {
    this.renderer = new FakeWidgetRenderer();
    this.container = new FakeElement("root");
  }

  static get $runtimeType(): ClassType<FakeHost> {
    return (FakeHost$rt ??= {
      kind: "class",
      name: "FakeHost",
      fullName: "Metanui.Ui.Scenarios.Fakes.FakeHost",
      namespace: "Metanui.Ui.Scenarios.Fakes",
      ctor: FakeHost,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      create: () => new FakeHost(),
      test: (v: unknown): v is FakeHost => v instanceof FakeHost,
    });
  }

  mount(root: Widget): IDisposable {
    return WidgetApp.mount(root, this.container, this.renderer);
  }

  print(): string {
    return this.container.printChildren();
  }
}
