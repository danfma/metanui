import { isType, type ClassType } from "metano-runtime";
import { IReadable$runtimeType, Reactivity, type IReadable } from "metanui-reactive/metanui/reactive";
import { Button } from "../core/button.js";
import { Component } from "../core/component.js";
import { empty } from "../core/flow.js";
import { HStack } from "../core/h-stack.js";
import { Label } from "../core/label.js";
import { alignCenter } from "../core/widget-modifiers.js";
import type { Widget } from "../core/widget.js";
import { class_ } from "../web/web-widget-extensions.js";

let Counter$rt: ClassType<Counter> | undefined;

export class Counter extends Component {
  declare private _label: string;
  declare private _labelBinding: (() => string) | null;
  declare private _onRemove: (() => void) | null;

  constructor(label: string = "") {
    super();
    this._label = label;
    this._labelBinding = null;
    this._onRemove = null;
  }

  static override get $runtimeType(): ClassType<Counter> {
    return (Counter$rt ??= {
      kind: "class",
      name: "Counter",
      fullName: "Metanui.Spike.Builders.Sample.Counter",
      namespace: "Metanui.Spike.Builders.Sample",
      ctor: Counter,
      base: () => Component.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is Counter => v instanceof Counter,
    });
  }

  label(label: string): Counter {
    this._label = label;
    this._labelBinding = null;

    return this;
  }

  bindLabelSource(source: IReadable<string>): Counter {
    this._labelBinding = () => source.value;

    return this;
  }

  bindLabelRead(read: () => string): Counter {
    this._labelBinding = read;

    return this;
  }

  bindLabel(source: IReadable<string>): Counter;
  bindLabel(read: () => string): Counter;
  bindLabel(...args: unknown[]): Counter {
    if (args.length === 1 && isType(args[0], IReadable$runtimeType)) {
      return this.bindLabelSource(args[0] as IReadable<string>);
    }

    if (args.length === 1 && typeof args[0] === "function") {
      return this.bindLabelRead(args[0] as () => string);
    }

    throw new Error("No matching overload for bindLabel");
  }

  onRemove(handler: () => void): Counter {
    this._onRemove = handler;

    return this;
  }

  protected override build(): Widget {
    const count = Reactivity.signal(0);

    return class_(alignCenter(new HStack(8)), "counter").children(new Label().bindTextRead(() => `${this.readLabel()}: ${count.value}`), new Button("-1").onClick(() => count.update((c: number) => (c - 1) | 0)), new Button("+1").onClick(() => count.update((c: number) => (c + 1) | 0)), this._onRemove != null ? new Button("remove").onClick(this._onRemove!) : empty());
  }

  private readLabel(): string {
    return this._labelBinding != null ? this._labelBinding() : this._label;
  }
}
