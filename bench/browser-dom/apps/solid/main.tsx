import { batch, createSelector, createSignal, For } from "solid-js";
import { render } from "solid-js/web";
import { createRowGenerator } from "../../shared/data.ts";

type SolidRow = {
  readonly id: number;
  readonly label: () => string;
  readonly setLabel: (updater: (prev: string) => string) => void;
};

const generateRows = createRowGenerator<SolidRow>((id, initialLabel) => {
  const [label, setLabel] = createSignal(initialLabel);

  return { id, label, setLabel };
});

function App() {
  const [rows, setRows] = createSignal<SolidRow[]>([]);
  const [selected, setSelected] = createSignal(0);
  const isSelected = createSelector(selected);

  const run = () => {
    setSelected(0);
    setRows(generateRows(1000));
  };

  const runLots = () => {
    setSelected(0);
    setRows(generateRows(10000));
  };

  const add = () => {
    const added = generateRows(1000);

    setRows((existing) => [...existing, ...added]);
  };

  const update = () => {
    batch(() => {
      const current = rows();

      for (let index = 0; index < current.length; index += 10) {
        current[index]!.setLabel((text) => `${text} !!!`);
      }
    });
  };

  const clear = () => {
    setSelected(0);
    setRows([]);
  };

  const swapRows = () => {
    setRows((existing) => {
      if (existing.length <= 998) {
        return existing;
      }

      const copy = [...existing];
      const temp = copy[1]!;

      copy[1] = copy[998]!;
      copy[998] = temp;

      return copy;
    });
  };

  const remove = (id: number) => {
    setRows((existing) => existing.filter((row) => row.id !== id));
  };

  return (
    <div class="bench-app">
      <div class="toolbar">
        <button id="run" onClick={run}>
          Create 1,000 rows
        </button>
        <button id="runlots" onClick={runLots}>
          Create 10,000 rows
        </button>
        <button id="add" onClick={add}>
          Append 1,000 rows
        </button>
        <button id="update" onClick={update}>
          Update every 10th row
        </button>
        <button id="clear" onClick={clear}>
          Clear
        </button>
        <button id="swaprows" onClick={swapRows}>
          Swap Rows
        </button>
      </div>
      <div id="tbody">
        <For each={rows()}>
          {(row) => (
            <div class={isSelected(row.id) ? "row danger" : "row"}>
              <span class="col-id">{row.id}</span>
              <button class="col-label" onClick={() => setSelected(row.id)}>
                {row.label()}
              </button>
              <button class="col-remove" onClick={() => remove(row.id)}>
                x
              </button>
            </div>
          )}
        </For>
      </div>
    </div>
  );
}

render(() => <App />, document.getElementById("app")!);
