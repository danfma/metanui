import { isType, type ClassType } from "metano-runtime";
import { IReadable$runtimeType, type IReadable } from "metanui-reactive/metanui/reactive";
import { fused } from "../core/bindings.js";
import { ElementWidget } from "../core/element-widget.js";
import type { MountContext } from "../core/mount-context.js";
import type { Widget } from "../core/widget.js";

let HtmlElement$rt: ClassType<HtmlElement> | undefined;

export class HtmlElement extends ElementWidget {
  declare private _text: string | null;
  declare private _textBinding: (() => string) | null;
  declare private _children: Widget[];
  declare private readonly _tagName: string;

  constructor(tagName: string) {
    super();
    this._text = null;
    this._textBinding = null;
    this._children = [];
    this._tagName = tagName;
  }

  static override get $runtimeType(): ClassType<HtmlElement> {
    return (HtmlElement$rt ??= {
      kind: "class",
      name: "HtmlElement",
      fullName: "Metanui.Spike.Builders.Web.HtmlElement",
      namespace: "Metanui.Spike.Builders.Web",
      ctor: HtmlElement,
      base: () => ElementWidget.$runtimeType,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      test: (v: unknown): v is HtmlElement => v instanceof HtmlElement,
    });
  }

  configure(configure: (obj: HTMLElement) => void): HtmlElement {
    this.addMountHook((native: Object) => configure(native as HTMLElement));

    return this;
  }

  text(text: string): HtmlElement {
    this._text = text;
    this._textBinding = null;

    return this;
  }

  bindTextSource(source: IReadable<string>): HtmlElement {
    this._textBinding = () => source.value;

    return this;
  }

  bindTextRead(read: () => string): HtmlElement {
    this._textBinding = read;

    return this;
  }

  bindText(source: IReadable<string>): HtmlElement;
  bindText(read: () => string): HtmlElement;
  bindText(...args: unknown[]): HtmlElement {
    if (args.length === 1 && isType(args[0], IReadable$runtimeType)) {
      return this.bindTextSource(args[0] as IReadable<string>);
    }

    if (args.length === 1 && typeof args[0] === "function") {
      return this.bindTextRead(args[0] as () => string);
    }

    throw new Error("No matching overload for bindText");
  }

  children(...children: Widget[]): HtmlElement {
    this._children = children;

    return this;
  }

  override mount(context: MountContext): void {
    const element = document.createElement(this._tagName);

    if (this._textBinding != null) {
      const read = this._textBinding;
      fused(() => element.textContent = read());
    } else if (this._text != null) {
      element.textContent = this._text;
    }

    const childContext = context.forChild(element);
    for (const child of this._children) {
      child.mount(childContext);
    }
    this.finishMount(context, element);
  }
}
