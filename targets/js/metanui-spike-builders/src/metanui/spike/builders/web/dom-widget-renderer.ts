import { stringSplit, stringSubstring, throwError, type ClassType } from "metano-runtime";
import { InvalidOperationException } from "metano-runtime/system/exceptions/invalid-operation-exception";
import { Alignment } from "../core/alignment.js";
import type { ElementStyle } from "../core/element-style.js";
import { IWidgetRenderer$runtimeType, type IWidgetRenderer } from "../core/i-widget-renderer.js";

let DomWidgetRenderer$rt: ClassType<DomWidgetRenderer> | undefined;

export class DomWidgetRenderer implements IWidgetRenderer {
  private static readonly savedDisplayAttribute: string = "data-metanui-display";

  static get $runtimeType(): ClassType<DomWidgetRenderer> {
    return (DomWidgetRenderer$rt ??= {
      kind: "class",
      name: "DomWidgetRenderer",
      fullName: "Metanui.Spike.Builders.Web.DomWidgetRenderer",
      namespace: "Metanui.Spike.Builders.Web",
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

  createLabel(text: string, fontSize: number | null, bold: boolean): Object {
    const element = document.createElement("span");
    element.textContent = text;

    if (fontSize != null) {
      element.style.setProperty("font-size", `${fontSize ?? throwError(new InvalidOperationException("Nullable object must have a value."))}px`);
    }

    if (bold) {
      element.style.setProperty("font-weight", "bold");
    }

    return element;
  }

  setLabelText(node: Object, value: string): void {
    (node as HTMLElement).textContent = value;
  }

  createButton(text: string, disabled: boolean): Object {
    const button = document.createElement("button") as HTMLButtonElement;
    button.textContent = text;
    button.disabled = disabled;

    return button;
  }

  setButtonText(node: Object, value: string): void {
    (node as HTMLButtonElement).textContent = value;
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

    if (style.width != null) {
      css.setProperty("width", `${style.width ?? throwError(new InvalidOperationException("Nullable object must have a value."))}px`);
    }

    if (style.height != null) {
      css.setProperty("height", `${style.height ?? throwError(new InvalidOperationException("Nullable object must have a value."))}px`);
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

  private static applyBoxSpacing(css: CSSStyleDeclaration, property: string, top: number | null, right: number | null, bottom: number | null, left: number | null): void {
    if (top != null && right != null && bottom != null && left != null && top === bottom && right === left) {
      css.setProperty(property, top === right ? `${top ?? throwError(new InvalidOperationException("Nullable object must have a value."))}px` : `${top ?? throwError(new InvalidOperationException("Nullable object must have a value."))}px ${right ?? throwError(new InvalidOperationException("Nullable object must have a value."))}px`);

      return;
    }

    if (top != null) {
      css.setProperty(`${property}-top`, `${top ?? throwError(new InvalidOperationException("Nullable object must have a value."))}px`);
    }

    if (right != null) {
      css.setProperty(`${property}-right`, `${right ?? throwError(new InvalidOperationException("Nullable object must have a value."))}px`);
    }

    if (bottom != null) {
      css.setProperty(`${property}-bottom`, `${bottom ?? throwError(new InvalidOperationException("Nullable object must have a value."))}px`);
    }

    if (left != null) {
      css.setProperty(`${property}-left`, `${left ?? throwError(new InvalidOperationException("Nullable object must have a value."))}px`);
    }
  }

  private static applyGridAxis(css: CSSStyleDeclaration, property: string, index: number | null, span: number | null): void {
    if (index != null) {
      const track = ((index ?? throwError(new InvalidOperationException("Nullable object must have a value."))) + 1) | 0;
      css.setProperty(property, span != null && (span ?? throwError(new InvalidOperationException("Nullable object must have a value."))) > 1 ? `${track} / span ${span ?? throwError(new InvalidOperationException("Nullable object must have a value."))}` : `${track}`);
    } else if (span != null && (span ?? throwError(new InvalidOperationException("Nullable object must have a value."))) > 1) {
      css.setProperty(property, `span ${span ?? throwError(new InvalidOperationException("Nullable object must have a value."))}`);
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
