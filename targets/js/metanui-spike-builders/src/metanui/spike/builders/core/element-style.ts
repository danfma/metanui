import type { ClassType } from "metano-runtime";
import { Alignment } from "./alignment.js";

let ElementStyle$rt: ClassType<ElementStyle> | undefined;

export class ElementStyle {
  declare paddingTop: number | null;
  declare paddingRight: number | null;
  declare paddingBottom: number | null;
  declare paddingLeft: number | null;
  declare marginTop: number | null;
  declare marginRight: number | null;
  declare marginBottom: number | null;
  declare marginLeft: number | null;
  declare width: number | null;
  declare height: number | null;
  declare fill: boolean;
  declare background: string | null;
  declare foreground: string | null;
  declare alignItems: Alignment;
  declare gridRow: number | null;
  declare gridColumn: number | null;
  declare gridRowSpan: number | null;
  declare gridColumnSpan: number | null;

  constructor() {
    this.paddingTop = null;
    this.paddingRight = null;
    this.paddingBottom = null;
    this.paddingLeft = null;
    this.marginTop = null;
    this.marginRight = null;
    this.marginBottom = null;
    this.marginLeft = null;
    this.width = null;
    this.height = null;
    this.fill = false;
    this.background = null;
    this.foreground = null;
    this.alignItems = Alignment.None;
    this.gridRow = null;
    this.gridColumn = null;
    this.gridRowSpan = null;
    this.gridColumnSpan = null;
  }

  static get $runtimeType(): ClassType<ElementStyle> {
    return (ElementStyle$rt ??= {
      kind: "class",
      name: "ElementStyle",
      fullName: "Metanui.Spike.Builders.Core.ElementStyle",
      namespace: "Metanui.Spike.Builders.Core",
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
