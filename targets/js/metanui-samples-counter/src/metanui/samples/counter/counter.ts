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
    div((__scope0) => {
      __scope0.className = "counter";
      span((__node0) => View.textFuncOfString(() => `${this.label.value}: ${count.value}`));
      button((__scope1) => {
        __scope1.textContent = "-1";
        onClick(__scope1, () => count.update((c: number) => (c - 1) | 0));
      });
      button((__scope2) => {
        __scope2.textContent = "+1";
        onClick(__scope2, () => count.update((c: number) => (c + 1) | 0));
      });

      if (onRemove != null) {
        button((__scope3) => {
          __scope3.textContent = "remove";
          onClick(__scope3, onRemove);
        });
      }
    });
  }
}
