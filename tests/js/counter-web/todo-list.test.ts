import { expect, test } from "bun:test";
import { attachRenderFixture, type FakeNode, findAll, flushMicrotasks } from "metanui-fake-dom";
import { TodoList } from "metanui-samples-counter/metanui/samples/counter";

// Evaluation of the Razor front-end (spike/razor-frontend): TodoList.razor and Card.razor, compiled by
// Metanui's generator and transpiled by Metano, on the fake DOM.

const { container, render } = attachRenderFixture();

const one = (scope: FakeNode, match: (node: FakeNode) => boolean) => {
  const found = findAll(scope, match);

  expect(found).toHaveLength(1);

  return found[0]!;
};

const byClass = (scope: FakeNode, className: string) => one(scope, (node) => node.className === className);

const mountTodos = () => {
  const target = container();

  render(target, () => TodoList.createDefault());

  const draft = byClass(target, "draft");
  const add = byClass(target, "add");

  return {
    target,
    draft,
    add,
    summary: () => byClass(target, "summary").textContent,
    items: () => findAll(target, (node) => node.nodeName === "li"),
    filter: byClass(target, "filter"),

    async type(text: string) {
      draft.value = text;
      draft.dispatch("input");
      await flushMicrotasks();
    },

    async click(node: FakeNode) {
      node.dispatch("click");
      await flushMicrotasks();
    },
  };
};

test("the card wraps the list: its title and the children written between its tags", () => {
  const { target } = mountTodos();
  const card = byClass(target, "card");

  expect(one(card, (node) => node.nodeName === "h3").textContent).toBe("Todos");
  expect(findAll(card, (node) => node.className === "draft")).toHaveLength(1);
});

test("the draft binds both ways and enables the add button", async () => {
  const todos = mountTodos();

  expect(todos.add.disabled).toBe(true);

  await todos.type("Milk");

  expect(todos.add.disabled).toBe(false);

  await todos.click(todos.add);

  expect(todos.draft.value).toBe("");
  expect(todos.add.disabled).toBe(true);
  expect(todos.items().map((item) => item.textContent)).toEqual(["Milk"]);
  expect(todos.summary()).toBe("1 of 1 left");
});

test("checking an item updates its class, the count and the filter, keeping its node", async () => {
  const todos = mountTodos();

  for (const text of ["Milk", "Eggs", "Bread"]) {
    await todos.type(text);
    await todos.click(todos.add);
  }

  const [milk, eggs] = todos.items();

  expect(eggs!.getAttribute("data-id")).toBe("2");

  await todos.click(one(eggs!, (node) => node.nodeName === "input"));

  expect(eggs!.className).toBe("done");
  expect(one(eggs!, (node) => node.nodeName === "input").checked).toBe(true);
  expect(todos.summary()).toBe("2 of 3 left");

  await todos.click(todos.filter);

  expect(todos.items().map((item) => item.textContent)).toEqual(["Milk", "Bread"]);
  expect(todos.items()[0]).toBe(milk!);
  expect(todos.filter.textContent).toBe("Show all");

  await todos.click(todos.filter);

  // Filtered out, Eggs left the keyed list and was disposed; shown again, it is rebuilt from its state.
  const back = todos.items()[1]!;

  expect(todos.items()).toHaveLength(3);
  expect(back).not.toBe(eggs!);
  expect(back.className).toBe("done");
  expect(one(back, (node) => node.nodeName === "input").checked).toBe(true);
});
