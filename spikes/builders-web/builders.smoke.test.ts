import { afterAll, afterEach, expect, test } from "bun:test";
import type { IDisposable } from "metano-runtime";
import { type FakeNode, findAll, flushMicrotasks, installFakeDocument } from "metanui-fake-dom";
import { ManualFlushScheduler, Reactivity } from "metanui-reactive/metanui/reactive";
import { CounterApp } from "metanui-spike-builders/metanui/spike/builders/sample";

const fakeDocument = installFakeDocument();
const mounted: IDisposable[] = [];

afterEach(() => {
  for (const handle of mounted.splice(0)) {
    handle.dispose();
  }

  Reactivity.useScheduler(new ManualFlushScheduler());
  Reactivity.flush();
});

afterAll(() => {
  fakeDocument.uninstall();
});

const mountApp = () => {
  const container = fakeDocument.document.createElement("main");
  const handle = CounterApp.start(container as unknown as HTMLElement);

  mounted.push(handle);

  return { container, handle };
};

const one = (scope: FakeNode, match: (node: FakeNode) => boolean) => {
  const found = findAll(scope, match);

  expect(found).toHaveLength(1);

  return found[0]!;
};

const counters = (scope: FakeNode) => findAll(scope, (node) => node.className === "counter");

const counterText = (counter: FakeNode) => one(counter, (node) => node.nodeName === "span").textContent;

const click = async (scope: FakeNode, label: string) => {
  one(scope, (node) => node.nodeName === "button" && node.textContent === label).dispatch("click");
  await flushMicrotasks();
};

const mountList = () => {
  const { container } = mountApp();
  const list = one(container, (node) => node.className === "counter-list");
  const grid = one(list, (node) => node.getAttribute("data-testid") === "summary-grid");

  return {
    list,
    grid,
    rows: () => counters(list),
    summary: () => grid.childNodes[1]!.textContent,
    // The Show hint sits directly under the list VStack between the Add button and the For items.
    hint: () => one(list, (node) => node.nodeName === "span" && node.parentNode === list && node.textContent !== "Counters").textContent,
    add: () => click(list, "Add counter"),
  };
};

test("standalone counter counts and two-way TextInput drives its bound label", async () => {
  const { container } = mountApp();
  const field = one(container, (node) => node.nodeName === "input" && node.type === "text");
  const solo = counters(container)[0]!;

  expect(field.value).toBe("Solo");
  expect(field.placeholder).toBe("Counter label");
  expect(counterText(solo)).toBe("Solo: 0");
  expect(findAll(solo, (node) => node.textContent === "remove")).toHaveLength(0);

  await click(solo, "+1");
  await click(solo, "+1");
  await click(solo, "-1");

  field.value = "Ada";
  field.dispatch("input");
  await flushMicrotasks();

  expect(counterText(solo)).toBe("Ada: 1");
});

test("counter list updates Computed grid summary and switches Show branches", async () => {
  const { rows, summary, hint, add } = mountList();

  expect(summary()).toBe("In list: 0");
  expect(hint()).toBe("No counters yet");

  await add();
  await add();
  await add();

  expect(rows().map(counterText)).toEqual(["#1: 0", "#2: 0", "#3: 0"]);
  expect(summary()).toBe("In list: 3");
  expect(hint()).toBe("Counters keep their own state");
});

test("keyed For keeps DOM identity and state across removals and renders no wrapper", async () => {
  const { list, rows, summary, add } = mountList();

  await add();
  await add();
  await add();
  await click(rows()[1]!, "+1");
  await click(rows()[1]!, "+1");
  await click(rows()[2]!, "-1");

  expect(rows().map(counterText)).toEqual(["#1: 0", "#2: 2", "#3: -1"]);

  const [first, second, third] = rows();

  await click(first!, "remove");

  expect(rows()).toHaveLength(2);
  expect(rows()[0]).toBe(second!);
  expect(rows()[1]).toBe(third!);
  expect(summary()).toBe("In list: 2");
  expect(first!.parentNode).toBeNull();

  // Listeners stay on the detached element, but its owner is disposed so its text binding stays frozen.
  await click(first!, "+1");
  expect(counterText(first!)).toBe("#1: 0");

  await add();
  await click(second!, "+1");

  expect(rows()[0]).toBe(second!);
  expect(rows().map(counterText)).toEqual(["#2: 3", "#3: -1", "#4: 0"]);

  const directElements = list.childNodes.filter((child) => !child.nodeName.startsWith("#"));

  expect(directElements.map((child) => child.nodeName)).toEqual([
    "span",
    "div",
    "div",
    "button",
    "span",
    "div",
    "div",
    "div",
  ]);
});

test("Checkbox BindChecked toggles Grid BindVisible and restores display grid", async () => {
  const { list, grid } = mountList();
  const checkbox = one(list, (node) => node.nodeName === "input" && node.type === "checkbox");

  expect(checkbox.checked).toBe(true);
  expect(grid.style.getPropertyValue("display")).toBe("grid");

  checkbox.checked = false;
  checkbox.dispatch("change");
  await flushMicrotasks();

  expect(grid.style.getPropertyValue("display")).toBe("none");

  checkbox.checked = true;
  checkbox.dispatch("change");
  await flushMicrotasks();

  expect(grid.style.getPropertyValue("display")).toBe("grid");
  expect(grid.getAttribute("data-metanui-display")).toBeNull();
});

test("Grid applies CSS track templates and child grid row/column placement", () => {
  const { grid } = mountList();

  expect(grid.style.getPropertyValue("display")).toBe("grid");
  expect(grid.style.getPropertyValue("grid-template-columns")).toBe("auto 1fr");
  expect(grid.style.getPropertyValue("grid-template-rows")).toBe("auto auto");
  expect(grid.style.getPropertyValue("gap")).toBe("8px");

  const summaryLabel = grid.childNodes[0]!;
  const countLabel = grid.childNodes[1]!;
  const stateLabel = grid.childNodes[2]!;
  const stateValue = grid.childNodes[3]!;

  expect(summaryLabel.style.getPropertyValue("grid-row")).toBe("1");
  expect(summaryLabel.style.getPropertyValue("grid-column")).toBe("1");
  expect(countLabel.style.getPropertyValue("grid-row")).toBe("1");
  expect(countLabel.style.getPropertyValue("grid-column")).toBe("2");
  expect(stateLabel.style.getPropertyValue("grid-row")).toBe("2");
  expect(stateLabel.style.getPropertyValue("grid-column")).toBe("1");
  expect(stateValue.style.getPropertyValue("grid-row")).toBe("2");
  expect(stateValue.style.getPropertyValue("grid-column")).toBe("2");
});

test("HTML escape hatches expose native attributes, raw elements, and typed canvas", () => {
  const { container } = mountApp();
  const root = one(container, (node) => node.getAttribute("data-testid") === "app-root");
  const textInput = one(root, (node) => node.nodeName === "input" && node.type === "text");
  const details = one(root, (node) => node.nodeName === "details");
  const summary = one(details, (node) => node.nodeName === "summary");
  const detailsLabel = one(details, (node) => node.nodeName === "span");
  const canvas = one(root, (node) => node.nodeName === "canvas");

  expect(root.style.getPropertyValue("padding")).toBe("24px");
  expect(textInput.getAttribute("autocomplete")).toBe("off");
  expect(summary.textContent).toBe("Raw HTML escape hatch");
  expect(detailsLabel.textContent).toBe("Native details inside VStack");
  expect(canvas.width).toBe(200);
  expect(canvas.height).toBe(60);
  expect(canvas.getAttribute("data-kind")).toBe("chart");
});

test("disposing the mount handle detaches root nodes and stops reactive updates", async () => {
  const { container, handle } = mountApp();
  const solo = counters(container)[0]!;

  expect(container.childNodes).toHaveLength(1);

  handle.dispose();

  expect(container.childNodes).toHaveLength(0);

  await click(solo, "+1");
  expect(counterText(solo)).toBe("Solo: 0");
});
