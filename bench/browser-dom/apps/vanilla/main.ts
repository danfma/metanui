import { createRowGenerator } from "../../shared/data.ts";

type VanillaRow = {
  readonly id: number;
  readonly el: HTMLElement;
  readonly labelText: Text;
  label: string;
};

function createButton(id: string, text: string): HTMLButtonElement {
  const button = document.createElement("button");

  button.id = id;
  button.appendChild(document.createTextNode(text));

  return button;
}

function createRowElement(id: number, label: string): VanillaRow {
  const el = document.createElement("div");

  el.className = "row";

  const idSpan = document.createElement("span");

  idSpan.className = "col-id";
  idSpan.appendChild(document.createTextNode(String(id)));

  const labelButton = document.createElement("button");

  labelButton.className = "col-label";

  const labelText = document.createTextNode(label);

  labelButton.appendChild(labelText);

  const removeButton = document.createElement("button");

  removeButton.className = "col-remove";
  removeButton.appendChild(document.createTextNode("x"));

  el.appendChild(idSpan);
  el.appendChild(labelButton);
  el.appendChild(removeButton);

  return { id, el, labelText, label };
}

function mount(container: HTMLElement) {
  const generateRows = createRowGenerator(createRowElement);
  const byId = new Map<number, VanillaRow>();
  const rowByButton = new WeakMap<EventTarget, VanillaRow>();
  let rows: VanillaRow[] = [];
  let selectedId = 0;

  const root = document.createElement("div");

  root.className = "bench-app";

  const toolbar = document.createElement("div");

  toolbar.className = "toolbar";

  const runBtn = createButton("run", "Create 1,000 rows");
  const runLotsBtn = createButton("runlots", "Create 10,000 rows");
  const addBtn = createButton("add", "Append 1,000 rows");
  const updateBtn = createButton("update", "Update every 10th row");
  const clearBtn = createButton("clear", "Clear");
  const swapBtn = createButton("swaprows", "Swap Rows");

  toolbar.append(runBtn, runLotsBtn, addBtn, updateBtn, clearBtn, swapBtn);

  const tbody = document.createElement("div");

  tbody.id = "tbody";

  const registerRow = (row: VanillaRow) => {
    byId.set(row.id, row);
    rowByButton.set(row.el.children[1]!, row);
    rowByButton.set(row.el.children[2]!, row);
  };

  const setSelected = (nextId: number) => {
    if (selectedId === nextId) {
      return;
    }

    if (selectedId !== 0) {
      const previous = byId.get(selectedId);

      if (previous !== undefined) {
        previous.el.className = "row";
      }
    }

    selectedId = nextId;

    if (nextId !== 0) {
      const current = byId.get(nextId);

      if (current !== undefined) {
        current.el.className = "row danger";
      }
    }
  };

  const replaceRows = (count: number) => {
    tbody.textContent = "";
    byId.clear();
    selectedId = 0;
    rows = generateRows(count);

    const fragment = document.createDocumentFragment();

    for (const row of rows) {
      registerRow(row);
      fragment.appendChild(row.el);
    }

    tbody.appendChild(fragment);
  };

  runBtn.addEventListener("click", () => replaceRows(1000));
  runLotsBtn.addEventListener("click", () => replaceRows(10000));

  addBtn.addEventListener("click", () => {
    const added = generateRows(1000);
    const fragment = document.createDocumentFragment();

    for (const row of added) {
      registerRow(row);
      rows.push(row);
      fragment.appendChild(row.el);
    }

    tbody.appendChild(fragment);
  });

  updateBtn.addEventListener("click", () => {
    for (let index = 0; index < rows.length; index += 10) {
      const row = rows[index]!;

      row.label = `${row.label} !!!`;
      row.labelText.data = row.label;
    }
  });

  clearBtn.addEventListener("click", () => {
    tbody.textContent = "";
    byId.clear();
    rows = [];
    selectedId = 0;
  });

  swapBtn.addEventListener("click", () => {
    if (rows.length <= 998) {
      return;
    }

    const row1 = rows[1]!;
    const row998 = rows[998]!;
    const afterRow1 = row1.el.nextSibling;
    const afterRow998 = row998.el.nextSibling;

    tbody.insertBefore(row998.el, afterRow1);
    tbody.insertBefore(row1.el, afterRow998);
    rows[1] = row998;
    rows[998] = row1;
  });

  tbody.addEventListener("click", (event) => {
    const target = event.target as Element | null;
    const button = target?.closest("button");

    if (button == null) {
      return;
    }

    const row = rowByButton.get(button);

    if (row === undefined) {
      return;
    }

    if (button.className === "col-remove") {
      tbody.removeChild(row.el);
      byId.delete(row.id);

      const index = rows.indexOf(row);

      if (index >= 0) {
        rows.splice(index, 1);
      }

      if (selectedId === row.id) {
        selectedId = 0;
      }

      return;
    }

    setSelected(row.id);
  });

  root.append(toolbar, tbody);
  container.appendChild(root);
}

mount(document.getElementById("app")!);
