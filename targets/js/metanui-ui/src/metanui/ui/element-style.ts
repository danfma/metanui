import type { ClassType } from "metano-runtime";
import { Alignment } from "./alignment.js";

let ElementStyle$rt: ClassType<ElementStyle> | undefined;

export class ElementStyle {
  static readonly unset: number = -2147483648;
  declare paddingTop: number;
  declare paddingRight: number;
  declare paddingBottom: number;
  declare paddingLeft: number;
  declare marginTop: number;
  declare marginRight: number;
  declare marginBottom: number;
  declare marginLeft: number;
  declare width: number;
  declare height: number;
  declare fill: boolean;
  declare background: string | null;
  declare foreground: string | null;
  declare alignItems: Alignment;
  declare gridRow: number;
  declare gridColumn: number;
  declare gridRowSpan: number;
  declare gridColumnSpan: number;

  constructor() {
    this.paddingTop = ElementStyle.unset;
    this.paddingRight = ElementStyle.unset;
    this.paddingBottom = ElementStyle.unset;
    this.paddingLeft = ElementStyle.unset;
    this.marginTop = ElementStyle.unset;
    this.marginRight = ElementStyle.unset;
    this.marginBottom = ElementStyle.unset;
    this.marginLeft = ElementStyle.unset;
    this.width = ElementStyle.unset;
    this.height = ElementStyle.unset;
    this.fill = false;
    this.background = null;
    this.foreground = null;
    this.alignItems = Alignment.Default;
    this.gridRow = ElementStyle.unset;
    this.gridColumn = ElementStyle.unset;
    this.gridRowSpan = ElementStyle.unset;
    this.gridColumnSpan = ElementStyle.unset;
  }

  static get $runtimeType(): ClassType<ElementStyle> {
    return (ElementStyle$rt ??= {
      kind: "class",
      name: "ElementStyle",
      fullName: "Metanui.Ui.ElementStyle",
      namespace: "Metanui.Ui",
      ctor: ElementStyle,
      interfaces: [],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      create: () => new ElementStyle(),
      test: (v: unknown): v is ElementStyle => v instanceof ElementStyle,
    });
  }
}
