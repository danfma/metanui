import { fused } from "../core/bindings.js";
import type { ElementWidget } from "../core/element-widget.js";
import type { TextInput } from "../core/text-input.js";

export function html<T extends ElementWidget>(widget: T, configure: (obj: HTMLElement) => void): T {
  widget.addMountHook((native: Object) => configure(native as HTMLElement));

  return widget;
}

export function htmlInput(widget: TextInput, configure: (obj: HTMLInputElement) => void): TextInput {
  widget.addMountHook((native: Object) => configure(native as HTMLInputElement));

  return widget;
}

export function class_<T extends ElementWidget>(widget: T, className: string): T {
  widget.addMountHook((native: Object) => appendClass(native as HTMLElement, className));

  return widget;
}

export function bindClass<T extends ElementWidget>(widget: T, read: () => string): T {
  widget.addMountHook((native: Object) => {
    const element = native as HTMLElement;
    fused(() => element.className = read());
  });

  return widget;
}

export function attr<T extends ElementWidget>(widget: T, name: string, value: string | null): T {
  widget.addMountHook((native: Object) => applyAttribute(native as HTMLElement, name, value));

  return widget;
}

export function bindAttr<T extends ElementWidget>(widget: T, name: string, read: () => string | null): T {
  widget.addMountHook((native: Object) => {
    const element = native as HTMLElement;
    fused(() => applyAttribute(element, name, read()));
  });

  return widget;
}

export function style<T extends ElementWidget>(widget: T, property: string, value: string | null): T {
  widget.addMountHook((native: Object) => applyStyle(native as HTMLElement, property, value));

  return widget;
}

export function bindStyle<T extends ElementWidget>(widget: T, property: string, read: () => string | null): T {
  widget.addMountHook((native: Object) => {
    const element = native as HTMLElement;
    fused(() => applyStyle(element, property, read()));
  });

  return widget;
}

export function on<T extends ElementWidget>(widget: T, eventName: string, handler: () => void): T {
  widget.addMountHook((native: Object) => (native as HTMLElement).addEventListener(eventName, handler));

  return widget;
}

function appendClass(element: HTMLElement, className: string): void {
  if (className.length === 0) {
    return;
  }

  element.className = element.className.length === 0 ? className : `${element.className} ${className}`;
}

function applyAttribute(element: HTMLElement, name: string, value: string | null): void {
  if (value == null) {
    element.removeAttribute(name);

    return;
  }

  element.setAttribute(name, value);
}

function applyStyle(element: HTMLElement, property: string, value: string | null): void {
  if (value == null) {
    element.style.removeProperty(property);

    return;
  }

  element.style.setProperty(property, value);
}
