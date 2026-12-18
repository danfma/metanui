import { isType } from "metano-runtime";
import { IReadable$runtimeType, type IReadable } from "metanui-reactive/metanui/reactive";
import { Component, Label, VStack, type Widget } from "metanui-ui/metanui/ui";

export class Card extends Component {
  declare private _title: string;
  declare private _titleBinding: (() => string) | null;
  declare private _children: Widget[];

  constructor() {
    super();
    this._title = "";
    this._titleBinding = null;
    this._children = [];
  }

  /** @internal */
  title(title: string): Card {
    this._title = title;
    this._titleBinding = null;

    return this;
  }

  /** @internal */
  bindTitleSource(source: IReadable<string>): Card {
    this._titleBinding = () => source.value;

    return this;
  }

  /** @internal */
  bindTitleRead(read: () => string): Card {
    this._titleBinding = read;

    return this;
  }

  /** @internal */
  bindTitle(source: IReadable<string>): Card;
  /** @internal */
  bindTitle(read: () => string): Card;
  bindTitle(...args: unknown[]): Card {
    if (args.length === 1 && isType(args[0], IReadable$runtimeType)) {
      return this.bindTitleSource(args[0] as IReadable<string>);
    }

    if (args.length === 1 && typeof args[0] === "function") {
      return this.bindTitleRead(args[0] as () => string);
    }

    throw new Error("No matching overload for bindTitle");
  }

  /** @internal */
  children(...children: Widget[]): Card {
    this._children = children;

    return this;
  }

  protected override build(): Widget {
    const label = new Label(this._title);
    const read = this._titleBinding;

    if (read != null) {
      label.bindTextRead(read);
    }

    return new VStack().children(label, ...this._children);
  }
}
