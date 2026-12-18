import { List } from "metano-runtime/system/collections";
import { expect, test } from "bun:test";
import {
  attachMountFixture,
  type FakeNode,
  findAll,
  findTag,
  flushMicrotasks,
  printChildren,
} from "metanui-fake-dom";
import {
  type IFlushScheduler,
  ManualFlushScheduler,
  Reactivity,
} from "metanui-reactive/metanui/reactive";
import {
  Button,
  for_SourceKeyItem,
  Label,
  showSourceThenOtherwise,
  VStack,
} from "metanui-ui/metanui/ui";
import { MicrotaskScheduler } from "metanui-ui-web/metanui/ui/web";

// WebApp.mount: microtask scheduler setup, disposal, and For/Show regions held by comment anchors.

const { container, mount } = attachMountFixture();

const snapshot = (items: string[]) => List.adopt(items, { fixedSize: true });

const elementChildren = (parent: FakeNode) =>
  parent.childNodes.filter((child) => !child.nodeName.startsWith("#"));

test("mount installs the microtask scheduler so writes flush on the next microtask", async () => {
  const target = container();
  const label = Reactivity.signal("a");

  mount(target, new Label().bindTextSource(label));

  expect(Reactivity.scheduler).toBeInstanceOf(MicrotaskScheduler);
  expect(printChildren(target)).toBe("<span>a</span>");

  label.value = "b";

  expect(printChildren(target)).toBe("<span>a</span>");

  await flushMicrotasks();

  expect(printChildren(target)).toBe("<span>b</span>");
});

test("mount replaces the core's default manual scheduler", () => {
  Reactivity.useScheduler(new ManualFlushScheduler());
  mount(container(), new Label("hi"));

  expect(Reactivity.scheduler).toBeInstanceOf(MicrotaskScheduler);
});

test("mounting twice keeps the scheduler installed on first mount", () => {
  mount(container(), new Label("one"));

  const installed = Reactivity.scheduler;

  mount(container(), new Label("two"));

  expect(Reactivity.scheduler).toBe(installed);
});

test("mount keeps a scheduler configured by the host", () => {
  const hostScheduler: IFlushScheduler = {
    schedule(flush: () => void): void {
      queueMicrotask(flush);
    },
  };

  Reactivity.useScheduler(hostScheduler);
  mount(container(), new Label("hi"));

  expect(Reactivity.scheduler).toBe(hostScheduler);
});

test("disposing the mount removes its nodes and stops reactive bindings", async () => {
  const target = container();
  const label = Reactivity.signal("a");
  const handle = mount(target, new Label().bindTextSource(label));
  const span = findTag(target, "span");

  handle.dispose();

  expect(printChildren(target)).toBe("");

  label.value = "b";
  await flushMicrotasks();

  expect(span.textContent).toBe("a");
});

test("For keeps its items between comment anchors, moves kept nodes, and adds no wrapper", async () => {
  const target = container();
  const items = Reactivity.signal(snapshot(["a", "b", "c"]));

  mount(
    target,
    new VStack().children(
      for_SourceKeyItem<string, string>(
        items,
        (item: string) => item,
        (item: string) => new Label(item),
      ),
    ),
  );

  const stack = findTag(target, "div");
  const rows = () => elementChildren(stack);
  const [a, b, c] = rows();

  expect(rows().map((row) => row.textContent)).toEqual(["a", "b", "c"]);
  expect(rows().every((row) => row.nodeName === "span")).toBe(true);
  expect(stack.childNodes.some((child) => child.nodeName === "#comment")).toBe(true);

  items.value = snapshot(["c", "a"]);
  await flushMicrotasks();

  expect(rows()).toEqual([c, a]);
  expect(b).toBeDefined();
  expect(b?.parentNode).toBeNull();

  items.value = snapshot(["c", "d", "a"]);
  await flushMicrotasks();

  expect(rows().map((row) => row.textContent)).toEqual(["c", "d", "a"]);
  expect(rows()[0]).toBe(c);
  expect(rows()[2]).toBe(a);
});

test("Show swaps its branch before its comment anchor", async () => {
  const target = container();
  const visible = Reactivity.signal(true);

  mount(
    target,
    new VStack().children(
      showSourceThenOtherwise(
        visible,
        () => new Label("on"),
        () => new Button("off"),
      ),
    ),
  );

  const stack = findTag(target, "div");

  expect(stack.textContent).toBe("on");
  expect(findAll(stack, (node) => node.nodeName === "#comment")).toHaveLength(1);

  visible.value = false;
  await flushMicrotasks();

  expect(stack.textContent).toBe("off");
  expect(findAll(stack, (node) => node.nodeName === "span")).toHaveLength(0);
  expect(findAll(stack, (node) => node.nodeName === "button")).toHaveLength(1);
  expect(stack.childNodes.at(-1)?.nodeName).toBe("#comment");
});
