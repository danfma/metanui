import { List, type IReadOnlyList } from "metano-runtime/system/collections";
import type { ClassType } from "metano-runtime";
import { linq, where } from "metano-runtime/system/linq";
import { Reactivity, type Signal } from "metanui-reactive/metanui/reactive";
import { button, h2, onClick, p, section, span } from "metanui-ui-web/metanui/ui/web";
import { Component, Prop, View } from "metanui-ui/metanui/ui";
import { CounterEntry } from "./counter-entry.js";
import { Counter } from "./counter.js";

let CounterList$rt: ClassType<CounterList> | undefined;

export class CounterList extends Component<CounterList> {
  declare private readonly _entries: Signal<IReadOnlyList<CounterEntry>>;
  declare private _nextId: number;

  constructor() {
    super();
    this._entries = Reactivity.signal<IReadOnlyList<CounterEntry>>(List.adopt<CounterEntry>([], { fixedSize: true }));
    this._nextId = 1;
  }

  static override get $runtimeType(): ClassType<CounterList> {
    return (CounterList$rt ??= {
      kind: "class",
      name: "CounterList",
      fullName: "Metanui.Samples.Counter.CounterList",
      namespace: "Metanui.Samples.Counter",
      ctor: CounterList,
      base: () => Component.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      create: () => new CounterList(),
      test: (v: unknown): v is CounterList => v instanceof CounterList,
    });
  }

  override build(): void {
    section((__e0) => {
      __e0.className = "counter-list";
      h2((__e1) => {
        View.textString("Counters");
      });
      p((__e2) => {
        View.textFuncOfString(() => `In list: ${this._entries.value.count}`);
      });
      button((__e3) => {
        onClick(__e3, this.addCounter.bind(this));
        View.textString("Add counter");
      });
      View.show(() => this._entries.value.count === 0, () => {
        span((__e4) => {
          View.textString("No counters yet");
        });
      }, () => {
        span((__e5) => {
          View.textString("Counters keep their own state");
        });
      });
      View.forItemsKeyRender<CounterEntry, number>(() => this._entries.value, (entry: CounterEntry) => entry.id, (entry: CounterEntry) => {
        Counter.createBuild((__node0: Counter) => {
          __node0.label = Prop.__implicitFromT(`#${entry.id}`);
          __node0.onRemove = () => this.removeCounter(entry.id);
        });
      });
    });
  }

  private addCounter(): void {
    const entry = new CounterEntry(this._nextId);
    this._nextId = (this._nextId + 1) | 0;
    this._entries.update((list: IReadOnlyList<CounterEntry>) => List.adopt<CounterEntry>([...list, entry], { fixedSize: true }));
  }

  private removeCounter(id: number): void {
    this._entries.update((list: IReadOnlyList<CounterEntry>) => List.adopt<CounterEntry>([...linq(list, where((entry: CounterEntry) => entry.id !== id))], { fixedSize: true }));
  }
}
