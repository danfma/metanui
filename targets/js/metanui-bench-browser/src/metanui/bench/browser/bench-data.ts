import { arrayLength, intRem, type ClassType } from "metano-runtime";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { BenchRow } from "./bench-row.js";

let BenchData$rt: ClassType<BenchData> | undefined;

export class BenchData {
  private static readonly adjectives: string[] = ["pretty", "large", "big", "small", "tall", "short", "long", "handsome", "plain", "quaint", "clean", "elegant", "easy", "angry", "crazy", "helpful", "mushy", "odd", "unsightly", "adorable", "important", "inexpensive", "cheap", "expensive", "fancy"];
  private static readonly colours: string[] = ["red", "yellow", "blue", "green", "pink", "brown", "purple", "brown", "white", "black", "orange"];
  private static readonly nouns: string[] = ["table", "chair", "house", "bbq", "desk", "car", "pony", "cookie", "sandwich", "burger", "pizza", "mouse", "keyboard"];
  declare private _nextId: number;

  constructor() {
    this._nextId = 1;
  }

  static get $runtimeType(): ClassType<BenchData> {
    return (BenchData$rt ??= {
      kind: "class",
      name: "BenchData",
      fullName: "Metanui.Bench.Browser.BenchData",
      namespace: "Metanui.Bench.Browser",
      ctor: BenchData,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      create: () => new BenchData(),
      test: (v: unknown): v is BenchData => v instanceof BenchData,
    });
  }

  createRows(count: number): BenchRow[] {
    const result = new Array(arrayLength(count)).fill(null);
    for (let index = 0; index < count; index++) {
      const id = ((this._nextId = (this._nextId + 1) | 0) - 1) | 0;
      const adj = BenchData.adjectives[intRem(id, BenchData.adjectives.length)]!;
      const colour = BenchData.colours[intRem(Math.imul(id, 3), BenchData.colours.length)]!;
      const noun = BenchData.nouns[intRem(Math.imul(id, 7), BenchData.nouns.length)]!;
      result[index] = new BenchRow(id, Reactivity.signal(`${adj ?? ""} ${colour ?? ""} ${noun ?? ""}`));
    }

    return result;
  }
}
