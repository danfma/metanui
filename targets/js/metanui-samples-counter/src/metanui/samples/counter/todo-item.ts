import type { ClassType } from "metano-runtime";
import { Reactivity, type Signal } from "metanui-reactive/metanui/reactive";

let TodoItem$rt: ClassType<TodoItem> | undefined;

export class TodoItem {
  declare readonly id: number;
  declare readonly text: string;
  declare readonly done: Signal<boolean>;

  constructor(id: number, text: string) {
    this.id = id;
    this.text = text;
    this.done = Reactivity.signal(false);
  }

  static get $runtimeType(): ClassType<TodoItem> {
    return (TodoItem$rt ??= {
      kind: "class",
      name: "TodoItem",
      fullName: "Metanui.Samples.Counter.TodoItem",
      namespace: "Metanui.Samples.Counter",
      ctor: TodoItem,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is TodoItem => v instanceof TodoItem,
    });
  }
}
