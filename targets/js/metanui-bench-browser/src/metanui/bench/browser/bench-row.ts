import type { ClassType } from "metano-runtime";
import type { Signal } from "metanui-reactive/metanui/reactive";

let BenchRow$rt: ClassType<BenchRow> | undefined;

export class BenchRow {
  declare readonly id: number;
  declare readonly label: Signal<string>;

  constructor(id: number, label: Signal<string>) {
    this.id = id;
    this.label = label;
  }

  static get $runtimeType(): ClassType<BenchRow> {
    return (BenchRow$rt ??= {
      kind: "class",
      name: "BenchRow",
      fullName: "Metanui.Bench.Browser.BenchRow",
      namespace: "Metanui.Bench.Browser",
      ctor: BenchRow,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is BenchRow => v instanceof BenchRow,
    });
  }
}
