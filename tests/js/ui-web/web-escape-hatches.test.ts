import { expect, test } from "bun:test";
import { attachMountFixture, type FakeNode, findTag, flushMicrotasks } from "metanui-fake-dom";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { Label, TextInput, VStack } from "metanui-ui/metanui/ui";
import {
  attr,
  bindAttr,
  bindClass,
  bindStyle,
  class_,
  element,
  html,
  HtmlElement,
  htmlInput,
  on,
  style,
} from "metanui-ui-web/metanui/ui/web";

const { container, mount } = attachMountFixture();

const asFake = (el: unknown) => el as FakeNode;

test("HtmlElement and Html.Element mount raw and typed DOM elements with children and in-place reactive text", async () => {
  const target = container();
  const status = Reactivity.signal("open");
  let canvasRef: FakeNode | null = null;

  mount(
    target,
    new VStack().children(
      new HtmlElement("details")
        .bindTextRead(() => status.value)
        .children(
          new HtmlElement("summary").text("Details"),
          new Label("Inside details"),
        ),
      element("canvas", (node: unknown) => {
        const fake = asFake(node);

        fake.width = 320;
        fake.height = 120;
        fake.setAttribute("data-chart", "bar");
        canvasRef = fake;
      }),
    ),
  );

  const details = findTag(target, "details");
  const textNode = details.firstChild;

  expect(textNode?.nodeName).toBe("#text");
  expect(textNode?.data).toBe("open");
  expect(findTag(details, "summary").textContent).toBe("Details");
  expect(findTag(details, "span").textContent).toBe("Inside details");

  status.value = "closed";
  await flushMicrotasks();

  // In-place Text update preserves existing child elements inside the same HtmlElement.
  expect(details.firstChild).toBe(textNode);
  expect(textNode?.data).toBe("closed");
  expect(findTag(details, "summary").textContent).toBe("Details");

  expect(canvasRef?.width).toBe(320);
  expect(canvasRef?.height).toBe(120);
  expect(canvasRef?.getAttribute("data-chart")).toBe("bar");
});

test("WebWidgetExtensions apply static and bound classes, attributes, styles, events, and Html/HtmlInput hooks", async () => {
  const target = container();
  const active = Reactivity.signal(true);
  const hint = Reactivity.signal<string | null>("ready");
  const tint = Reactivity.signal<string | null>("red");
  let clicks = 0;

  const box = new VStack();

  class_(box, "card");
  class_(box, "elevated");
  attr(box, "role", "region");
  attr(box, "data-removed", null);
  style(box, "border-color", "blue");
  style(box, "outline", null);
  bindClass(box, () => (active.value ? "card active" : "card"));
  bindAttr(box, "aria-status", () => hint.value);
  bindStyle(box, "color", () => tint.value);
  on(box, "dblclick", () => {
    clicks++;
  });
  html(box, (el) => asFake(el).setAttribute("data-hook", "ran"));

  const input = new TextInput("Email");

  htmlInput(input, (el) => asFake(el).setAttribute("autocomplete", "email"));

  mount(target, new VStack().children(box, input));

  const stack = findTag(target, "div");
  const card = stack.childNodes[0]!;
  const inputNode = findTag(stack, "input");

  expect(card.className).toBe("card active");
  expect(card.getAttribute("role")).toBe("region");
  expect(card.getAttribute("data-hook")).toBe("ran");
  expect(card.getAttribute("aria-status")).toBe("ready");
  expect(card.style.getPropertyValue("border-color")).toBe("blue");
  expect(card.style.getPropertyValue("color")).toBe("red");
  expect(inputNode.getAttribute("autocomplete")).toBe("email");

  card.dispatch("dblclick");

  expect(clicks).toBe(1);

  active.value = false;
  hint.value = null;
  tint.value = null;
  await flushMicrotasks();

  expect(card.className).toBe("card");
  expect(card.getAttribute("aria-status")).toBeNull();
  expect(card.style.getPropertyValue("color")).toBe("");
});
