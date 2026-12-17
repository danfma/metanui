import type { IDisposable } from "metano-runtime";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { Border } from "../core/border.js";
import { Label } from "../core/label.js";
import { TextInput } from "../core/text-input.js";
import { VStack } from "../core/v-stack.js";
import { paddingAll } from "../core/widget-modifiers.js";
import type { Widget } from "../core/widget.js";
import { HtmlElement } from "../web/html-element.js";
import { elementStringActionOfTElement } from "../web/html.js";
import { WebApp } from "../web/web-app.js";
import { html, htmlInput } from "../web/web-widget-extensions.js";
import { CounterList } from "./counter-list.js";
import { Counter } from "./counter.js";

export class CounterApp {
  private constructor() { }

  static start(container: HTMLElement): IDisposable {
    return WebApp.mount(CounterApp.build(), container);
  }

  static build(): Widget {
    const name = Reactivity.signal("Solo");

    return html(paddingAll<VStack>(new VStack(16), 24), (el) => el.setAttribute("data-testid", "app-root")).children(new Label("Metanui builders").fontSize(24).bold(), htmlInput(new TextInput("Counter label").bindValueSignal(name), (el) => el.setAttribute("autocomplete", "off")), new Counter().bindLabelSource(name), paddingAll<Border>(new Border(), 12).cornerRadius(8).borderWidth(1).borderColor("#ccc").child(new CounterList()), new HtmlElement("details").children(new HtmlElement("summary").text("Raw HTML escape hatch"), new Label("Native details inside VStack")), elementStringActionOfTElement<HTMLCanvasElement>("canvas", (canvas) => {
      canvas.width = 200;
      canvas.height = 60;
      canvas.setAttribute("data-kind", "chart");
    }));
  }
}
