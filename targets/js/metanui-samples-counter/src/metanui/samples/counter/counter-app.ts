import type { IDisposable } from "metano-runtime";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { HtmlElement, WebApp, element, html, htmlInput } from "metanui-ui-web/metanui/ui/web";
import { Border, Label, TextInput, VStack, padding, type Widget } from "metanui-ui/metanui/ui";
import { CounterList } from "./counter-list.js";
import { Counter } from "./counter.js";

export class CounterApp {
  private constructor() { }

  static start(container: HTMLElement): IDisposable {
    return WebApp.mount(CounterApp.build(), container);
  }

  static build(): Widget {
    const name = Reactivity.signal("Solo");

    return html(padding<VStack>(new VStack(16), 24), (el) => el.setAttribute("data-testid", "app-root")).children(new Label("Metanui counters").fontSize(24).bold(), htmlInput(new TextInput("Counter label").bindValueSignal(name), (el) => el.setAttribute("autocomplete", "off")), new Counter().bindLabelSource(name), padding<Border>(new Border(), 12).cornerRadius(8).borderWidth(1).borderColor("#ccc").child(new CounterList()), new HtmlElement("details").children(new HtmlElement("summary").text("Raw HTML escape hatch"), new Label("Native details inside VStack")), element<HTMLCanvasElement>("canvas", (canvas) => {
      canvas.width = 200;
      canvas.height = 60;
      canvas.setAttribute("data-kind", "chart");
    }));
  }
}
