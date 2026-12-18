import { stringSplit, stringSubstring, type ClassType } from "metano-runtime";
import { Alignment, ElementStyle, IWidgetRenderer$runtimeType, type IWidgetRenderer } from "metanui-ui/metanui/ui";

let DomWidgetRenderer$rt: ClassType<DomWidgetRenderer> | undefined;

export class DomWidgetRenderer implements IWidgetRenderer {
  private static readonly savedDisplayAttribute: string = "data-metanui-display";

  static get $runtimeType(): ClassType<DomWidgetRenderer> {
    return (DomWidgetRenderer$rt ??= {
      kind: "class",
      name: "DomWidgetRenderer",
      fullName: "Metanui.Ui.Web.DomWidgetRenderer",
      namespace: "Metanui.Ui.Web",
      ctor: DomWidgetRenderer,
      interfaces: [
        () => IWidgetRenderer$runtimeType,
      ],
      typeParameters: [],
      isAbstract: false,
      isValueType: false,
      create: () => new DomWidgetRenderer(),
      test: (v: unknown): v is DomWidgetRenderer => v instanceof DomWidgetRenderer,
    });
  }

  createAnchor(): Object {
    return document.createComment("");
  }

  insert(parent: Object, node: Object, before: Object | null): void {
    (parent as Node).insertBefore(node as Node, before as Node);
  }

  remove(parent: Object, node: Object): void {
    (parent as Node).removeChild(node as Node);
  }

  createStack(vertical: boolean, spacing: number): Object {
    const element = document.createElement("div");
    element.style.setProperty("display", "flex");
    element.style.setProperty("flex-direction", vertical ? "column" : "row");

    if (spacing > 0) {
      element.style.setProperty("gap", `${spacing}px`);
    }

    return element;
  }

  createGrid(rows: string | null, columns: string | null, spacing: number): Object {
    const element = document.createElement("div");
    element.style.setProperty("display", "grid");

    if (rows != null) {
      element.style.setProperty("grid-template-rows", DomWidgetRenderer.toCssTracks(rows));
    }

    if (columns != null) {
      element.style.setProperty("grid-template-columns", DomWidgetRenderer.toCssTracks(columns));
    }

    if (spacing > 0) {
      element.style.setProperty("gap", `${spacing}px`);
    }

    return element;
  }

  createBorder(borderWidth: number, borderColor: string | null, cornerRadius: number): Object {
    const element = document.createElement("div");

    if (borderWidth > 0 || borderColor != null) {
      element.style.setProperty("border-style", "solid");
    }

    if (borderWidth > 0) {
      element.style.setProperty("border-width", `${borderWidth}px`);
    }

    if (borderColor != null) {
      element.style.setProperty("border-color", borderColor);
    }

    if (cornerRadius > 0) {
      element.style.setProperty("border-radius", `${cornerRadius}px`);
    }

    return element;
  }

  createLabel(text: string, fontSize: number, bold: boolean): Object {
    const element = document.createElement("span");
    element.insertBefore(document.createTextNode(text), null);

    if (fontSize > 0) {
      element.style.setProperty("font-size", `${fontSize}px`);
    }

    if (bold) {
      element.style.setProperty("font-weight", "bold");
    }

    return element;
  }

  setLabelText(node: Object, value: string): void {
    DomWidgetRenderer.setElementText(node as HTMLElement, value);
  }

  createButton(text: string, disabled: boolean): Object {
    const button = document.createElement("button") as HTMLButtonElement;
    button.insertBefore(document.createTextNode(text), null);
    button.disabled = disabled;

    return button;
  }

  setButtonText(node: Object, value: string): void {
    DomWidgetRenderer.setElementText(node as HTMLElement, value);
  }

  setButtonDisabled(node: Object, disabled: boolean): void {
    (node as HTMLButtonElement).disabled = disabled;
  }

  onButtonClick(node: Object, handler: () => void): void {
    (node as HTMLElement).addEventListener("click", handler);
  }

  createTextInput(placeholder: string, value: string, disabled: boolean): Object {
    const input = document.createElement("input") as HTMLInputElement;
    input.type = "text";
    input.placeholder = placeholder;
    input.value = value;
    input.disabled = disabled;

    return input;
  }

  setTextInputValue(node: Object, value: string): void {
    const input = node as HTMLInputElement;

    if (input.value !== value) {
      input.value = value;
    }
  }

  setTextInputDisabled(node: Object, disabled: boolean): void {
    (node as HTMLInputElement).disabled = disabled;
  }

  onTextInput(node: Object, handler: (obj: string) => void): void {
    const input = node as HTMLInputElement;
    input.addEventListener("input", () => handler(input.value));
  }

  createCheckbox(label: string, isChecked: boolean): Object {
    const input = document.createElement("input") as HTMLInputElement;
    input.type = "checkbox";
    input.checked = isChecked;

    if (label.length > 0) {
      input.setAttribute("aria-label", label);
    }

    return input;
  }

  setCheckboxChecked(node: Object, value: boolean): void {
    const input = node as HTMLInputElement;

    if (input.checked !== value) {
      input.checked = value;
    }
  }

  onCheckboxChanged(node: Object, handler: (obj: boolean) => void): void {
    const input = node as HTMLInputElement;
    input.addEventListener("change", () => handler(input.checked));
  }

  applyLayout(node: Object, style: ElementStyle): void {
    const css = (node as HTMLElement).style;
    DomWidgetRenderer.applyBoxSpacing(css, "padding", style.paddingTop, style.paddingRight, style.paddingBottom, style.paddingLeft);
    DomWidgetRenderer.applyBoxSpacing(css, "margin", style.marginTop, style.marginRight, style.marginBottom, style.marginLeft);

    if (style.width !== ElementStyle.unset) {
      css.setProperty("width", `${style.width}px`);
    }

    if (style.height !== ElementStyle.unset) {
      css.setProperty("height", `${style.height}px`);
    }

    if (style.fill) {
      css.setProperty("flex", "1");
    }

    if (style.background != null) {
      css.setProperty("background", style.background);
    }

    if (style.foreground != null) {
      css.setProperty("color", style.foreground);
    }

    const align = DomWidgetRenderer.toCssAlignItems(style.alignItems);

    if (align != null) {
      css.setProperty("align-items", align);
    }

    DomWidgetRenderer.applyGridAxis(css, "grid-row", style.gridRow, style.gridRowSpan);
    DomWidgetRenderer.applyGridAxis(css, "grid-column", style.gridColumn, style.gridColumnSpan);
  }

  setVisible(node: Object, visible: boolean): void {
    const element = node as HTMLElement;
    const current = element.style.getPropertyValue("display");

    if (!visible) {
      if (current.length > 0 && current !== "none") {
        element.setAttribute(DomWidgetRenderer.savedDisplayAttribute, current);
      }

      element.style.setProperty("display", "none");

      return;
    }

    if (current !== "none") {
      return;
    }

    const saved = element.getAttribute(DomWidgetRenderer.savedDisplayAttribute);

    if (saved != null) {
      element.style.setProperty("display", saved);
      element.removeAttribute(DomWidgetRenderer.savedDisplayAttribute);
    } else {
      element.style.removeProperty("display");
    }
  }

  private static setElementText(element: HTMLElement, value: string): void {
    const firstChild = element.firstChild;

    if (firstChild != null) {
      (firstChild as Text).data = value;

      return;
    }

    element.textContent = value;
  }

  private static applyBoxSpacing(css: CSSStyleDeclaration, property: string, top: number, right: number, bottom: number, left: number): void {
    if (top !== ElementStyle.unset && right !== ElementStyle.unset && bottom !== ElementStyle.unset && left !== ElementStyle.unset && top === bottom && right === left) {
      css.setProperty(property, top === right ? `${top}px` : `${top}px ${right}px`);

      return;
    }

    if (top !== ElementStyle.unset) {
      css.setProperty(`${property}-top`, `${top}px`);
    }

    if (right !== ElementStyle.unset) {
      css.setProperty(`${property}-right`, `${right}px`);
    }

    if (bottom !== ElementStyle.unset) {
      css.setProperty(`${property}-bottom`, `${bottom}px`);
    }

    if (left !== ElementStyle.unset) {
      css.setProperty(`${property}-left`, `${left}px`);
    }
  }

  private static applyGridAxis(css: CSSStyleDeclaration, property: string, index: number, span: number): void {
    if (index !== ElementStyle.unset) {
      const track = (index + 1) | 0;
      css.setProperty(property, span > 1 ? `${track} / span ${span}` : `${track}`);
    } else if (span > 1) {
      css.setProperty(property, `span ${span}`);
    }
  }

  private static toCssAlignItems(alignment: Alignment): string | null {
    return alignment === Alignment.Start ? "flex-start" : alignment === Alignment.Center ? "center" : alignment === Alignment.End ? "flex-end" : alignment === Alignment.Stretch ? "stretch" : null;
  }

  private static toCssTracks(spec: string): string {
    const parts = stringSplit(spec, ",", false);
    let joined = "";
    for (const part of parts) {
      const trimmed = part.trim();

      if (trimmed.length === 0) {
        continue;
      }

      const css = DomWidgetRenderer.normalizeTrack(trimmed);
      joined = joined.length === 0 ? css : `${joined ?? ""} ${css ?? ""}`;
    }

    return joined;
  }

  private static normalizeTrack(token: string): string {
    if (token === "Auto" || token === "auto") {
      return "auto";
    }

    if (token === "*") {
      return "1fr";
    }

    if (token.endsWith("*")) {
      return `${stringSubstring(token, 0, token.length - 1)}fr`;
    }

    if (DomWidgetRenderer.isAllDigits(token)) {
      return `${token}px`;
    }

    return token;
  }

  private static isAllDigits(value: string): boolean {
    if (value.length === 0) {
      return false;
    }

    {
      const $s = value;
      for (let $i = 0; $i < $s.length; $i++) {
        const ch = $s[$i]!;
        if (ch < "0" || ch > "9") {
          return false;
        }
      }
    }

    return true;
  }
}
