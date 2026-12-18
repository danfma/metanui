import { List, type IReadOnlyList } from "metano-runtime/system/collections";
import { arrayLength, type IDisposable } from "metano-runtime";
import { Reactivity, type Signal } from "metanui-reactive/metanui/reactive";
import { WebApp, attr, bindClass, class_ } from "metanui-ui-web/metanui/ui/web";
import { Button, Component, HStack, Label, VStack, for_, type Widget } from "metanui-ui/metanui/ui";
import { BenchData } from "./bench-data.js";
import type { BenchRow } from "./bench-row.js";

class BenchApp$BenchBoard extends Component {
  declare private readonly _data: BenchData;
  declare private readonly _rows: Signal<IReadOnlyList<BenchRow>>;
  declare private readonly _selected: Signal<number>;

  constructor() {
    super();
    this._data = new BenchData();
    this._rows = Reactivity.signal<IReadOnlyList<BenchRow>>(List.adopt<BenchRow>([], { fixedSize: true }));
    this._selected = Reactivity.signal(0);
  }

  protected override build(): Widget {
    return class_(new VStack(12), "bench-app").children(class_(new HStack(8), "toolbar").children(attr(new Button("Create 1,000 rows"), "id", "run").onClick(this.runThousand.bind(this)), attr(new Button("Create 10,000 rows"), "id", "runlots").onClick(this.runTenThousand.bind(this)), attr(new Button("Append 1,000 rows"), "id", "add").onClick(this.appendThousand.bind(this)), attr(new Button("Update every 10th row"), "id", "update").onClick(this.updateEveryTenth.bind(this)), attr(new Button("Clear"), "id", "clear").onClick(this.clearRows.bind(this)), attr(new Button("Swap Rows"), "id", "swaprows").onClick(this.swapRows.bind(this))), attr(new VStack(4), "id", "tbody").children(for_<BenchRow, number>(this._rows, (row: BenchRow) => row.id, (row: BenchRow) => bindClass(new HStack(8), () => this._selected.value === row.id ? "row danger" : "row").children(class_(new Label(row.id.toString()), "col-id"), class_(new Button(), "col-label").bindTextSource(row.label).onClick(() => this._selected.value = row.id), class_(new Button("x"), "col-remove").onClick(() => this.removeRow(row.id))))));
  }

  private runThousand(): void {
    this._selected.value = 0;
    this._rows.value = List.adopt<BenchRow>(this._data.createRows(1000), { fixedSize: true });
  }

  private runTenThousand(): void {
    this._selected.value = 0;
    this._rows.value = List.adopt<BenchRow>(this._data.createRows(10000), { fixedSize: true });
  }

  private appendThousand(): void {
    const added = this._data.createRows(1000);
    this._rows.update((existing: IReadOnlyList<BenchRow>) => List.adopt<BenchRow>(BenchApp$BenchBoard.appendArray(existing, added), { fixedSize: true }));
  }

  private updateEveryTenth(): void {
    const list = this._rows.peek();
    for (let index = 0; index < list.count; index = (index + 10) | 0) {
      list.get(index).label.update((text: string) => `${text} !!!`);
    }
  }

  private clearRows(): void {
    this._selected.value = 0;
    this._rows.value = List.adopt<BenchRow>([], { fixedSize: true });
  }

  private swapRows(): void {
    this._rows.update((existing: IReadOnlyList<BenchRow>) => {
      if (existing.count <= 998) {
        return existing;
      }

      const copy = new Array(arrayLength(existing.count)).fill(null);
      for (let index = 0; index < existing.count; index++) {
        copy[index] = existing.get(index);
      }
      const $part0 = copy;
      const $part1 = copy;
      const $part2 = copy[998]!;
      const $part3 = copy[1]!;
      $part0[1] = $part2;
      $part1[998] = $part3;

      return List.adopt<BenchRow>(copy, { fixedSize: true });
    });
  }

  private removeRow(id: number): void {
    this._rows.update((existing: IReadOnlyList<BenchRow>) => BenchApp$BenchBoard.removeFromArray(existing, id));
  }

  private static appendArray(existing: IReadOnlyList<BenchRow>, added: BenchRow[]): BenchRow[] {
    const copy = new Array(arrayLength((existing.count + added.length) | 0)).fill(null);
    for (let index = 0; index < existing.count; index++) {
      copy[index] = existing.get(index);
    }
    for (let offset = 0; offset < added.length; offset++) {
      copy[(existing.count + offset) | 0] = added[offset]!;
    }

    return copy;
  }

  private static removeFromArray(existing: IReadOnlyList<BenchRow>, id: number): IReadOnlyList<BenchRow> {
    let targetIndex = -1;
    for (let index = 0; index < existing.count; index++) {
      if (existing.get(index).id === id) {
        targetIndex = index;
        break;
      }
    }

    if (targetIndex < 0) {
      return existing;
    }

    const copy = new Array(arrayLength((existing.count - 1) | 0)).fill(null);
    for (let index = 0; index < targetIndex; index++) {
      copy[index] = existing.get(index);
    }
    for (let index = (targetIndex + 1) | 0; index < existing.count; index++) {
      copy[(index - 1) | 0] = existing.get(index);
    }

    return List.adopt<BenchRow>(copy, { fixedSize: true });
  }
}

export class BenchApp {
  private constructor() { }

  static start(container: HTMLElement): IDisposable {
    return WebApp.mount(BenchApp.build(), container);
  }

  static build(): Widget {
    return new BenchApp$BenchBoard();
  }
}
