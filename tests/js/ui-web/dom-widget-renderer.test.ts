import { afterAll, expect, test } from "bun:test";
import { type FakeNode, installFakeDocument } from "metanui-fake-dom";
import { Alignment, ElementStyle } from "metanui-ui/metanui/ui";
import { DomWidgetRenderer } from "metanui-ui-web/metanui/ui/web";

const fakeDocument = installFakeDocument();
const renderer = new DomWidgetRenderer();

afterAll(() => {
  fakeDocument.uninstall();
});

const asNode = (handle: unknown) => handle as FakeNode;

test("createLabel and setLabelText update the existing Text child node in place", () => {
  const span = asNode(renderer.createLabel("initial", 18, true));
  const textNode = span.firstChild;

  expect(span.nodeName).toBe("span");
  expect(textNode?.nodeName).toBe("#text");
  expect(textNode?.data).toBe("initial");
  expect(span.style.getPropertyValue("font-size")).toBe("18px");
  expect(span.style.getPropertyValue("font-weight")).toBe("bold");

  renderer.setLabelText(span, "updated");

  expect(span.firstChild).toBe(textNode);
  expect(textNode?.data).toBe("updated");
  expect(span.textContent).toBe("updated");
});

test("createLabel omits font-size and font-weight when unset and createButton updates Text in place", () => {
  const label = asNode(renderer.createLabel("plain", 0, false));
  const button = asNode(renderer.createButton("Go", false));
  const buttonText = button.firstChild;

  expect(label.style.getPropertyValue("font-size")).toBe("");
  expect(label.style.getPropertyValue("font-weight")).toBe("");
  expect(button.nodeName).toBe("button");
  expect(buttonText?.nodeName).toBe("#text");

  renderer.setButtonText(button, "Done");

  expect(button.firstChild).toBe(buttonText);
  expect(buttonText?.data).toBe("Done");

  // Fallback path when no firstChild exists.
  label.removeChild(label.firstChild!);
  renderer.setLabelText(label, "fallback");

  expect(label.textContent).toBe("fallback");
});

test("stacks and borders map to flex and border CSS properties", () => {
  const vstack = asNode(renderer.createStack(true, 12));
  const hstack = asNode(renderer.createStack(false, 0));
  const border = asNode(renderer.createBorder(2, "#222", 8));

  expect(vstack.style.getPropertyValue("display")).toBe("flex");
  expect(vstack.style.getPropertyValue("flex-direction")).toBe("column");
  expect(vstack.style.getPropertyValue("gap")).toBe("12px");

  expect(hstack.style.getPropertyValue("flex-direction")).toBe("row");
  expect(hstack.style.getPropertyValue("gap")).toBe("");

  expect(border.style.getPropertyValue("border-style")).toBe("solid");
  expect(border.style.getPropertyValue("border-width")).toBe("2px");
  expect(border.style.getPropertyValue("border-color")).toBe("#222");
  expect(border.style.getPropertyValue("border-radius")).toBe("8px");
});

test("createGrid normalizes track specs and applyLayout formats box spacing and grid placement", () => {
  const grid = asNode(renderer.createGrid("Auto, 40", "*, 2*, 50%", 6));

  expect(grid.style.getPropertyValue("display")).toBe("grid");
  expect(grid.style.getPropertyValue("grid-template-rows")).toBe("auto 40px");
  expect(grid.style.getPropertyValue("grid-template-columns")).toBe("1fr 2fr 50%");
  expect(grid.style.getPropertyValue("gap")).toBe("6px");

  const cell = asNode(renderer.createLabel("cell", 0, false));
  const style = new ElementStyle();

  style.paddingTop = 8;
  style.paddingBottom = 8;
  style.paddingLeft = 16;
  style.paddingRight = 16;
  style.marginTop = 4;
  style.width = 120;
  style.height = 36;
  style.fill = true;
  style.background = "#eee";
  style.foreground = "#111";
  style.alignItems = Alignment.Stretch;
  style.gridRow = 1;
  style.gridRowSpan = 2;
  style.gridColumnSpan = 3;

  renderer.applyLayout(cell, style);

  expect(cell.style.getPropertyValue("padding")).toBe("8px 16px");
  expect(cell.style.getPropertyValue("margin-top")).toBe("4px");
  expect(cell.style.getPropertyValue("margin-right")).toBe("");
  expect(cell.style.getPropertyValue("width")).toBe("120px");
  expect(cell.style.getPropertyValue("height")).toBe("36px");
  expect(cell.style.getPropertyValue("flex")).toBe("1");
  expect(cell.style.getPropertyValue("background")).toBe("#eee");
  expect(cell.style.getPropertyValue("color")).toBe("#111");
  expect(cell.style.getPropertyValue("align-items")).toBe("stretch");
  expect(cell.style.getPropertyValue("grid-row")).toBe("2 / span 2");
  expect(cell.style.getPropertyValue("grid-column")).toBe("span 3");
});

test("setVisible saves and restores non-default display and removes temporary display when none existed", () => {
  const flex = asNode(renderer.createStack(true, 0));
  const plain = asNode(renderer.createLabel("ok", 0, false));

  renderer.setVisible(flex, false);

  expect(flex.style.getPropertyValue("display")).toBe("none");
  expect(flex.getAttribute("data-metanui-display")).toBe("flex");

  renderer.setVisible(flex, true);

  expect(flex.style.getPropertyValue("display")).toBe("flex");
  expect(flex.getAttribute("data-metanui-display")).toBeNull();

  // Calling show when already visible is a no-op; hiding and restoring plain clears display.
  renderer.setVisible(plain, true);
  renderer.setVisible(plain, false);

  expect(plain.style.getPropertyValue("display")).toBe("none");
  expect(plain.getAttribute("data-metanui-display")).toBeNull();

  renderer.setVisible(plain, true);

  expect(plain.style.getPropertyValue("display")).toBe("");
});

test("TextInput and Checkbox avoid redundant DOM property writes and support aria-label", () => {
  const input = asNode(renderer.createTextInput("Hint", "hello", false));
  const checkbox = asNode(renderer.createCheckbox("Accept", true));

  expect(input.placeholder).toBe("Hint");
  expect(checkbox.getAttribute("aria-label")).toBe("Accept");

  let valueWrites = 0;
  let storedValue = "hello";

  Object.defineProperty(input, "value", {
    get: () => storedValue,
    set: (next: string) => {
      valueWrites++;
      storedValue = next;
    },
  });

  renderer.setTextInputValue(input, "hello");

  expect(valueWrites).toBe(0);

  renderer.setTextInputValue(input, "world");

  expect(valueWrites).toBe(1);

  let checkedWrites = 0;
  let storedChecked = true;

  Object.defineProperty(checkbox, "checked", {
    get: () => storedChecked,
    set: (next: boolean) => {
      checkedWrites++;
      storedChecked = next;
    },
  });

  renderer.setCheckboxChecked(checkbox, true);

  expect(checkedWrites).toBe(0);

  renderer.setCheckboxChecked(checkbox, false);

  expect(checkedWrites).toBe(1);
});
