import type { ClassType } from "metano-runtime";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { button, div, onClick, span } from "metanui-ui-web/metanui/ui/web";
import { Component, Prop, View } from "metanui-ui/metanui/ui";

let Counter$rt: ClassType<Counter> | undefined;

export class Counter extends Component<Counter> {
  declare label: Prop<string>;
  declare onRemove: (() => void) | null;

  constructor() {
    super();
    this.label = Prop.__implicitFromT("");
    this.onRemove = null;
  }

  static override get $runtimeType(): ClassType<Counter> {
    return (Counter$rt ??= {
      kind: "class",
      name: "Counter",
      fullName: "Metanui.Samples.Counter.Counter",
      namespace: "Metanui.Samples.Counter",
      ctor: Counter,
      base: () => Component.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      create: () => new Counter(),
      test: (v: unknown): v is Counter => v instanceof Counter,
    });
  }

  override build(): void {
    const count = Reactivity.signal(0);
    const onRemove = this.onRemove;
    div((__e0) => {
      __e0.className = "counter";
      span((__e1) => {
        View.textFuncOfString(() => `${this.label.value}: ${count.value}`);
      });
      button((__e2) => {
        onClick(__e2, () => count.update((c: number) => (c - 1) | 0));
        View.textString("-1");
      });
      button((__e3) => {
        onClick(__e3, () => count.update((c: number) => (c + 1) | 0));
        View.textString("+1");
      });

      if (onRemove != null) {
        button((__e4) => {
          onClick(__e4, onRemove);
          View.textString("remove");
        });
      }
    });
  }
}
