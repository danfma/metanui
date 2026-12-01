import { List, type IReadOnlyList } from "metano-runtime/system/collections";
import type { ClassType } from "metano-runtime";
import { count, linq, where } from "metano-runtime/system/linq";
import { Reactivity, type Signal } from "metanui-reactive/metanui/reactive";
import { button, input, li, onClick, onInput, p, span, ul } from "metanui-ui-web/metanui/ui/web";
import { Component, Prop, View } from "metanui-ui/metanui/ui";
import { Card } from "./card.js";
import { TodoItem } from "./todo-item.js";

let TodoList$rt: ClassType<TodoList> | undefined;

export class TodoList extends Component<TodoList> {
  declare private readonly _draft: Signal<string>;
  declare private readonly _items: Signal<IReadOnlyList<TodoItem>>;
  declare private readonly _onlyOpen: Signal<boolean>;
  declare private _nextId: number;

  constructor() {
    super();
    this._draft = Reactivity.signal("");
    this._items = Reactivity.signal<IReadOnlyList<TodoItem>>(List.adopt<TodoItem>([], { fixedSize: true }));
    this._onlyOpen = Reactivity.signal(false);
    this._nextId = 1;
  }

  static override get $runtimeType(): ClassType<TodoList> {
    return (TodoList$rt ??= {
      kind: "class",
      name: "TodoList",
      fullName: "Metanui.Samples.Counter.TodoList",
      namespace: "Metanui.Samples.Counter",
      ctor: TodoList,
      base: () => Component.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      create: () => new TodoList(),
      test: (v: unknown): v is TodoList => v instanceof TodoList,
    });
  }

  private add(): void {
    const item = new TodoItem(this._nextId, this._draft.peek());
    this._nextId = (this._nextId + 1) | 0;
    this._items.update((list: IReadOnlyList<TodoItem>) => List.adopt<TodoItem>([...list, item], { fixedSize: true }));
    this._draft.value = "";
  }

  private toggleFilter(): void {
    this._onlyOpen.value = !this._onlyOpen.peek();
  }

  override build(): void {
    const remaining = Reactivity.computed(() => linq(this._items.value, count((item: TodoItem) => !item.done.value)));
    const visible = Reactivity.computed<IReadOnlyList<TodoItem>>(() => this._onlyOpen.value ? List.adopt<TodoItem>([...linq(this._items.value, where((item: TodoItem) => !item.done.value))], { fixedSize: true }) : this._items.value);
    Card.createBuild((__node0: Card) => {
      __node0.title = Prop.__implicitFromT("Todos");
      __node0.content = () => {
        input((__e0) => {
          __e0.className = "draft";
          View.bindWrite(() => __e0.value = this._draft.value);
          onInput(__e0, (__value: string) => this._draft.value = __value);
        });
        button((__e1) => {
          __e1.className = "add";
          onClick(__e1, this.add.bind(this));
          View.bindWrite(() => __e1.disabled = this._draft.value.length === 0);
          View.textString("Add");
        });
        p((__e2) => {
          __e2.className = "summary";
          View.textFuncOfString(() => `${remaining.value} of ${this._items.value.count} left`);
        });
        ul((__e3) => {
          View.forItemsKeyRender<TodoItem, number>(() => visible.value, (item: TodoItem) => item.id, (item: TodoItem) => {
            li((__e4) => {
              View.bindWrite(() => __e4.className = item.done.value ? "done" : "open");
              __e4.setAttribute("data-id", `${item.id}`);
              input((__e5) => {
                __e5.setAttribute("type", "checkbox");
                View.bindWrite(() => __e5.checked = item.done.value);
                onClick(__e5, () => item.done.value = !item.done.value);
              });
              span((__e6) => {
                View.textString(`${item.text}`);
              });
            });
          });
        });
        button((__e7) => {
          __e7.className = "filter";
          onClick(__e7, this.toggleFilter.bind(this));
          View.textFuncOfString(() => `${this._onlyOpen.value ? "Show all" : "Only open"}`);
        });
      };
    });
  }
}
