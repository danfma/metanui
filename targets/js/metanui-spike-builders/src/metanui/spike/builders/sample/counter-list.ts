import { List, type IReadOnlyList } from "metano-runtime/system/collections";
import type { ClassType } from "metano-runtime";
import { linq, where } from "metano-runtime/system/linq";
import { Reactivity, type Computed, type Signal } from "metanui-reactive/metanui/reactive";
import { Button } from "../core/button.js";
import { Checkbox } from "../core/checkbox.js";
import { Component } from "../core/component.js";
import { for_SourceKeyItem, showWhenThenOtherwise } from "../core/flow.js";
import { Grid } from "../core/grid.js";
import { HStack } from "../core/h-stack.js";
import { Label } from "../core/label.js";
import { VStack } from "../core/v-stack.js";
import { alignCenter, bindVisibleSource, column, row } from "../core/widget-modifiers.js";
import type { Widget } from "../core/widget.js";
import { class_, html } from "../web/web-widget-extensions.js";
import { CounterEntry } from "./counter-entry.js";
import { Counter } from "./counter.js";

let CounterList$rt: ClassType<CounterList> | undefined;

export class CounterList extends Component {
  declare private readonly _entries: Signal<IReadOnlyList<CounterEntry>>;
  declare private readonly _showSummary: Signal<boolean>;
  declare private readonly _count: Computed<number>;
  declare private _nextId: number;

  constructor() {
    super();
    this._entries = undefined!;
    this._showSummary = undefined!;
    this._count = undefined!;
    this._nextId = 1;
    this._entries = Reactivity.signal<IReadOnlyList<CounterEntry>>(List.adopt<CounterEntry>([], { fixedSize: true }));
    this._showSummary = Reactivity.signal(true);
    this._count = Reactivity.computed(() => this._entries.value.count);
  }

  static override get $runtimeType(): ClassType<CounterList> {
    return (CounterList$rt ??= {
      kind: "class",
      name: "CounterList",
      fullName: "Metanui.Spike.Builders.Sample.CounterList",
      namespace: "Metanui.Spike.Builders.Sample",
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

  protected override build(): Widget {
    return html(class_(new VStack(8), "counter-list"), (el) => el.setAttribute("data-testid", "counter-list")).children(new Label("Counters").fontSize(20).bold(), alignCenter(new HStack(6)).children(new Checkbox("Show summary").bindChecked(this._showSummary), new Label("Show summary")), html(bindVisibleSource<Grid>(new Grid("Auto, Auto", "Auto, *", 8), this._showSummary), (el) => el.setAttribute("data-testid", "summary-grid")).children(column(row(new Label("Summary:").bold(), 0), 0), column(row(new Label().bindTextSourceFormat<number>(this._count, (n: number) => `In list: ${n}`), 0), 1), column(row(new Label("State:"), 1), 0), column(row(new Label("Keyed items"), 1), 1)), new Button("Add counter").onClick(this.addCounter.bind(this)), showWhenThenOtherwise(() => this._entries.value.count === 0, () => new Label("No counters yet"), () => new Label("Counters keep their own state")), for_SourceKeyItem<CounterEntry, number>(this._entries, (entry: CounterEntry) => entry.id, (entry: CounterEntry) => new Counter(`#${entry.id}`).onRemove(() => this.removeCounter(entry.id))));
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
