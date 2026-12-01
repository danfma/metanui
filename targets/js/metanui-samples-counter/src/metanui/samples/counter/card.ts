import type { ClassType } from "metano-runtime";
import { Component, Prop, View } from "metanui-ui/metanui/ui";
import { h3, section } from "metanui-ui-web/metanui/ui/web";

let Card$rt: ClassType<Card> | undefined;

export class Card extends Component<Card> {
  declare title: Prop<string>;

  constructor() {
    super();
    this.title = Prop.__implicitFromT("");
  }

  static override get $runtimeType(): ClassType<Card> {
    return (Card$rt ??= {
      kind: "class",
      name: "Card",
      fullName: "Metanui.Samples.Counter.Card",
      namespace: "Metanui.Samples.Counter",
      ctor: Card,
      base: () => Component.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      create: () => new Card(),
      test: (v: unknown): v is Card => v instanceof Card,
    });
  }

  override build(): void {
    section((__e0) => {
      __e0.className = "card";
      h3((__e1) => {
        View.textFuncOfString(() => `${this.title.value}`);
      });
      this.content?.();
    });
  }
}
