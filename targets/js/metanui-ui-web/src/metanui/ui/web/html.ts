import { isString } from "metano-runtime";
import { HtmlElement } from "./html-element.js";

export function elementStringActionOfTElement<TElement extends HTMLElement>(tagName: string, configure: (obj: TElement) => void): HtmlElement {
  return new HtmlElement(tagName).configure((native) => configure(native as unknown as TElement));
}

export function elementStringActionOfHTMLElementOrNull(tagName: string, configure: ((obj: HTMLElement) => void) | null = null): HtmlElement {
  const element = new HtmlElement(tagName);

  if (configure != null) {
    element.configure(configure);
  }

  return element;
}

export function element<TElement extends HTMLElement>(tagName: string, configure: (obj: TElement) => void): HtmlElement;
export function element(tagName: string, configure: ((obj: HTMLElement) => void) | null): HtmlElement;
export function element(...args: unknown[]): any {
  if (args.length === 2 && isString(args[0]) && typeof args[1] === "function") {
    return elementStringActionOfTElement(args[0] as any, args[1] as any);
  }

  if (args.length >= 1 && args.length <= 2 && isString(args[0]) && (args[1] === undefined || args[1] === null || typeof args[1] === "function")) {
    return elementStringActionOfHTMLElementOrNull(args[0] as string, args[1] as ((obj: HTMLElement) => void) | null);
  }

  throw new Error("No matching overload for element");
}
