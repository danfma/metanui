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

  private addCounter(): void {
    const entry = new CounterEntry(this._nextId);
    this._nextId = (this._nextId + 1) | 0;
    this._entries.update((list: IReadOnlyList<CounterEntry>) => List.adopt<CounterEntry>([...list, entry], { fixedSize: true }));
  }

  private removeCounter(id: number): void {
    this._entries.update((list: IReadOnlyList<CounterEntry>) => List.adopt<CounterEntry>([...linq(list, where((entry: CounterEntry) => entry.id !== id))], { fixedSize: true }));
  }

  override build(): void {
    section((__scope0) => {
      __scope0.className = "counter-list";
      h2((__node0) => View.textString("Counters"));
      p((__node1) => View.textFuncOfString(() => `In list: ${this._entries.value.count}`));
      button((__scope1) => {
        __scope1.textContent = "Add counter";
        onClick(__scope1, this.addCounter.bind(this));
      });
      View.show(() => this._entries.value.count === 0, () => {
        span((__node2) => View.textString("No counters yet"));
      }, () => {
        span((__node3) => View.textString("Counters keep their own state"));
      });
      View.forItemsKeyRender<CounterEntry, number>(() => this._entries.value, (entry: CounterEntry) => entry.id, (entry: CounterEntry) => {
        Counter.createBuild((__node4: Counter) => {
          __node4.label = Prop.__implicitFromT(`#${entry.id}`);
          __node4.onRemove = () => this.removeCounter(entry.id);
        });
      });
    });
  }
}
