import { afterAll, expect, test } from "bun:test";
import { installFakeDocument, printChildren } from "./fake-dom.ts";

// The fake DOM follows the browser where the adapter's tests depend on it.

const fakeDocument = installFakeDocument();
const { document } = fakeDocument;

afterAll(() => {
  fakeDocument.uninstall();
});

test("a listener registered twice for the same type runs once", () => {
  const element = document.createElement("button");
  const calls: string[] = [];
  const listener = () => calls.push("click");

  element.addEventListener("click", listener);
  element.addEventListener("click", listener);
  element.dispatch("click");

  expect(element.listenerCount("click")).toBe(1);
  expect(calls).toEqual(["click"]);
});

test("inserting a node before itself leaves it in place", () => {
  const parent = document.createElement("div");
  const first = document.createElement("h1");
  const second = document.createElement("h2");

  parent.appendChild(first);
  parent.appendChild(second);
  parent.insertBefore(first, first);

  expect(printChildren(parent)).toBe("<h1></h1><h2></h2>");
});

test("textContent of a text node replaces its data", () => {
  const text = document.createTextNode("a");

  text.textContent = "b";

  expect(text.data).toBe("b");
  expect(text.childNodes).toHaveLength(0);
});

test("style tracks properties and removes empty or null writes", () => {
  const element = document.createElement("div");

  element.style.setProperty("display", "flex");
  element.style.setProperty("gap", "8px");

  expect(element.style.getPropertyValue("display")).toBe("flex");
  expect(element.style.getPropertyValue("gap")).toBe("8px");

  element.style.setProperty("gap", null);

  expect(element.style.getPropertyValue("gap")).toBe("");
  expect(element.style.removeProperty("display")).toBe("flex");
  expect(element.style.getPropertyValue("display")).toBe("");
});

test("attributes can be set, read, and removed", () => {
  const element = document.createElement("div");

  expect(element.getAttribute("data-id")).toBeNull();

  element.setAttribute("data-id", "42");

  expect(element.getAttribute("data-id")).toBe("42");

  element.removeAttribute("data-id");

  expect(element.getAttribute("data-id")).toBeNull();
});

test("firstChild reflects the first inserted child node or null when empty", () => {
  const parent = document.createElement("div");
  const first = document.createTextNode("one");
  const second = document.createElement("span");

  expect(parent.firstChild).toBeNull();

  parent.appendChild(first);
  parent.appendChild(second);

  expect(parent.firstChild).toBe(first);
  expect(parent.firstChild?.nodeName).toBe("#text");

  parent.removeChild(first);

  expect(parent.firstChild).toBe(second);

  parent.removeChild(second);

  expect(parent.firstChild).toBeNull();

  parent.textContent = "reassigned";

  expect(parent.firstChild?.nodeName).toBe("#text");
  expect(parent.firstChild?.data).toBe("reassigned");

  parent.textContent = "";

  expect(parent.firstChild).toBeNull();
});
