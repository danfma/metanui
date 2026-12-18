import { List, type IReadOnlyList } from "metano-runtime/system/collections";
import type { IDisposable } from "metano-runtime";
import { ManualFlushScheduler, Reactivity, type Signal } from "metanui-reactive/metanui/reactive";
import { Counter, CounterEntry } from "metanui-samples-counter/metanui/samples/counter";
import { for_SourceKeyItem, WidgetApp } from "metanui-ui/metanui/ui";
import { DomWidgetRenderer } from "metanui-ui-web/metanui/ui/web";
import { type FakeNode, installFakeDocument } from "metanui-fake-dom";
import { median } from "../statistics.ts";

type Stats = {
  readonly medianMs: number;
  readonly minMs: number;
  readonly maxMs: number;
};

type MountedList = {
  readonly container: FakeNode;
  setRows(entries: CounterEntry[]): void;
  getRows(): FakeNode[];
  dispose(): void;
};

type BaselineTable = {
  readonly timesMs: Record<string, number>;
  readonly heapKb: Record<number, number>;
};

// Pre-optimization medians recorded in spikes/BUILDERS-SPIKE.md (Metano 5.1.1).
const SPIKE_BASELINES: Record<"JSC" | "V8", BaselineTable> = {
  JSC: {
    timesMs: {
      "mount 1,000 rows": 4.00,
      "mount 10,000 rows": 57.77,
      "update every 10th of 1,000": 0.20,
      "update single row x1,000": 0.31,
      "swap 2 rows (1 <-> 998 of 1,000)": 1.70,
      "append 1,000 rows (to 1,000)": 7.62,
      "remove 1 row (mid of 1,000)": 0.14,
      "clear 1,000 rows": 0.61,
      "dispose 1,000 rows": 0.54,
    },
    heapKb: {
      1000: 750.6,
      10000: 140276.9,
    },
  },
  V8: {
    timesMs: {
      "mount 1,000 rows": 13.06,
      "mount 10,000 rows": 226.63,
      "update every 10th of 1,000": 0.69,
      "update single row x1,000": 2.20,
      "swap 2 rows (1 <-> 998 of 1,000)": 3.54,
      "append 1,000 rows (to 1,000)": 24.61,
      "remove 1 row (mid of 1,000)": 0.89,
      "clear 1,000 rows": 1.90,
      "dispose 1,000 rows": 1.68,
    },
    heapKb: {
      1000: 35180.0,
      10000: 351210.0,
    },
  },
};

const fakeDom = installFakeDocument();
const renderer = new DomWidgetRenderer();
const removeNoop = () => {};

const forceGc = () => {
  const host = globalThis as { Bun?: { gc(sync: boolean): void }; gc?: () => void };

  if (host.Bun !== undefined) {
    host.Bun.gc(true);

    return;
  }

  host.gc?.();
};

const assert = (condition: boolean, message: string) => {
  if (!condition) {
    throw new Error(`Benchmark assertion failed: ${message}`);
  }
};

const runtimeEngine = (): "JSC" | "V8" => {
  const host = globalThis as { Bun?: unknown };

  return host.Bun !== undefined ? "JSC" : "V8";
};

const runtimeLabel = (): string => {
  const host = globalThis as { Bun?: { version: string } };

  if (host.Bun !== undefined) {
    return `Bun ${host.Bun.version} (JSC)`;
  }

  return `Node ${process.version} (V8)`;
};

const createEntries = (startId: number, count: number): CounterEntry[] => {
  const result: CounterEntry[] = [];

  for (let offset = 0; offset < count; offset++) {
    result.push(new CounterEntry(startId + offset));
  }

  return result;
};

const mountList = (count: number): MountedList => {
  const container = fakeDom.document.createElement("div");

  const entries: Signal<IReadOnlyList<CounterEntry>> = Reactivity.signal<IReadOnlyList<CounterEntry>>(
    List.adopt<CounterEntry>(createEntries(1, count), { fixedSize: true }),
  );

  const root = for_SourceKeyItem<CounterEntry, number>(
    entries,
    (entry: CounterEntry) => entry.id,
    (entry: CounterEntry) => new Counter(`#${entry.id}`).onRemove(removeNoop),
  );

  const handle: IDisposable = WidgetApp.mount(root, container as unknown as Object, renderer);

  return {
    container,

    setRows(next: CounterEntry[]) {
      entries.value = List.adopt<CounterEntry>(next, { fixedSize: true });
      Reactivity.flush();
    },

    getRows() {
      return container.childNodes.filter((child) => child.nodeName === "div");
    },

    dispose() {
      handle.dispose();
      Reactivity.flush();
    },
  };
};

const summarize = (samples: readonly number[]): Stats => ({
  medianMs: median(samples),
  minMs: Math.min(...samples),
  maxMs: Math.max(...samples),
});

const measure = (warmups: number, rounds: number, fn: () => number): Stats => {
  for (let w = 0; w < warmups; w++) {
    fn();
  }

  const samples: number[] = [];

  for (let r = 0; r < rounds; r++) {
    forceGc();
    samples.push(fn());
  }

  return summarize(samples);
};

const benchMount = (count: number): number => {
  const t0 = performance.now();
  const mounted = mountList(count);
  const elapsed = performance.now() - t0;

  assert(mounted.getRows().length === count, `mount ${count}`);
  mounted.dispose();

  return elapsed;
};

const benchUpdateEvery10th = (count: number): number => {
  const mounted = mountList(count);
  const rows = mounted.getRows();
  const plusButtons: FakeNode[] = [];

  for (let index = 0; index < rows.length; index += 10) {
    plusButtons.push(rows[index]!.childNodes[2]!);
  }

  const t0 = performance.now();

  for (const button of plusButtons) {
    button.dispatch("click");
  }

  Reactivity.flush();

  const elapsed = performance.now() - t0;

  assert(rows[0]!.childNodes[0]!.textContent === "#1: 1", "row 0 updated");
  assert(rows[1]!.childNodes[0]!.textContent === "#2: 0", "row 1 unchanged");
  assert(rows[990]!.childNodes[0]!.textContent === "#991: 1", "row 990 updated");

  mounted.dispose();

  return elapsed;
};

const benchSingleRowClicks = (clicks: number): number => {
  const mounted = mountList(100);
  const rows = mounted.getRows();
  const plusButton = rows[0]!.childNodes[2]!;
  const labelNode = rows[0]!.childNodes[0]!;

  const t0 = performance.now();

  for (let step = 0; step < clicks; step++) {
    plusButton.dispatch("click");
    Reactivity.flush();
  }

  const elapsed = performance.now() - t0;

  assert(labelNode.textContent === `#1: ${clicks}`, `clicked ${clicks} times`);
  mounted.dispose();

  return elapsed;
};

const benchSwap = (count: number): number => {
  const mounted = mountList(count);
  const base = createEntries(1, count);
  const beforeRows = mounted.getRows();
  const row1 = beforeRows[1]!;
  const row998 = beforeRows[count - 2]!;
  const swapped = [...base];

  swapped[1] = base[count - 2]!;
  swapped[count - 2] = base[1]!;

  const t0 = performance.now();
  mounted.setRows(swapped);
  const elapsed = performance.now() - t0;
  const afterRows = mounted.getRows();

  assert(afterRows[1] === row998, "swap index 1");
  assert(afterRows[count - 2] === row1, "swap index 998");

  mounted.dispose();

  return elapsed;
};

const benchAppend = (initialCount: number, appendCount: number): number => {
  const mounted = mountList(initialCount);
  const base = createEntries(1, initialCount);
  const appended = [...base, ...createEntries(initialCount + 1, appendCount)];
  const firstRow = mounted.getRows()[0]!;

  const t0 = performance.now();
  mounted.setRows(appended);
  const elapsed = performance.now() - t0;
  const afterRows = mounted.getRows();

  assert(afterRows.length === initialCount + appendCount, "append length");
  assert(afterRows[0] === firstRow, "append keeps existing node");

  mounted.dispose();

  return elapsed;
};

const benchRemoveMiddle = (count: number): number => {
  const mounted = mountList(count);
  const base = createEntries(1, count);
  const middleIndex = Math.floor(count / 2);
  const next = [...base.slice(0, middleIndex), ...base.slice(middleIndex + 1)];
  const removedRow = mounted.getRows()[middleIndex]!;

  const t0 = performance.now();
  mounted.setRows(next);
  const elapsed = performance.now() - t0;

  assert(mounted.getRows().length === count - 1, "remove middle length");
  assert(removedRow.parentNode === null, "removed row detached");

  mounted.dispose();

  return elapsed;
};

const benchClear = (count: number): number => {
  const mounted = mountList(count);

  const t0 = performance.now();
  mounted.setRows([]);
  const elapsed = performance.now() - t0;

  assert(mounted.getRows().length === 0, "clear");
  mounted.dispose();

  return elapsed;
};

const benchDispose = (count: number): number => {
  const mounted = mountList(count);

  const t0 = performance.now();
  mounted.dispose();
  const elapsed = performance.now() - t0;

  assert(mounted.getRows().length === 0, "dispose");

  return elapsed;
};

const measureRetainedHeapBytes = (count: number, rounds: number): number => {
  mountList(count).dispose();
  forceGc();

  const deltas: number[] = [];

  for (let round = 0; round < rounds; round++) {
    forceGc();

    const before = process.memoryUsage().heapUsed;
    const mounted = mountList(count);

    forceGc();

    const after = process.memoryUsage().heapUsed;

    assert(mounted.getRows().length === count, "heap check");
    deltas.push(after - before);
    mounted.dispose();
    forceGc();
  }

  return median(deltas);
};

const fmtMs = (stats: Stats): string =>
  `${stats.medianMs.toFixed(2)} ms (${stats.minMs.toFixed(2)}..${stats.maxMs.toFixed(2)})`;

const fmtDelta = (current: number, baseline: number): string => {
  const pct = (current / baseline - 1) * 100;
  const sign = pct >= 0 ? "+" : "";

  return `${sign}${pct.toFixed(1)}%`;
};

const fmtKb = (bytes: number): string => `${(bytes / 1024).toFixed(1)} KB`;

const runAll = () => {
  Reactivity.useScheduler(new ManualFlushScheduler());

  const baseline = SPIKE_BASELINES[runtimeEngine()];

  console.log(`Runtime: ${runtimeLabel()}`);
  console.log("");
  console.log("| Workload | Metanui.Ui v2 (median, min..max) | Spike baseline | vs Spike |");
  console.log("|---|---:|---:|---:|");

  const workloads: Array<{
    readonly label: string;
    readonly warmups: number;
    readonly rounds: number;
    readonly run: () => number;
  }> = [
    { label: "mount 1,000 rows", warmups: 2, rounds: 7, run: () => benchMount(1000) },
    { label: "mount 10,000 rows", warmups: 1, rounds: 3, run: () => benchMount(10000) },
    {
      label: "update every 10th of 1,000",
      warmups: 2,
      rounds: 7,
      run: () => benchUpdateEvery10th(1000),
    },
    {
      label: "update single row x1,000",
      warmups: 2,
      rounds: 5,
      run: () => benchSingleRowClicks(1000),
    },
    {
      label: "swap 2 rows (1 <-> 998 of 1,000)",
      warmups: 2,
      rounds: 7,
      run: () => benchSwap(1000),
    },
    {
      label: "append 1,000 rows (to 1,000)",
      warmups: 1,
      rounds: 5,
      run: () => benchAppend(1000, 1000),
    },
    {
      label: "remove 1 row (mid of 1,000)",
      warmups: 2,
      rounds: 7,
      run: () => benchRemoveMiddle(1000),
    },
    { label: "clear 1,000 rows", warmups: 1, rounds: 5, run: () => benchClear(1000) },
    { label: "dispose 1,000 rows", warmups: 1, rounds: 5, run: () => benchDispose(1000) },
  ];

  for (const workload of workloads) {
    const result = measure(workload.warmups, workload.rounds, workload.run);
    const spikeMs = baseline.timesMs[workload.label]!;

    console.log(
      `| ${workload.label} | ${fmtMs(result)} | ${spikeMs.toFixed(2)} ms | ${fmtDelta(result.medianMs, spikeMs)} |`,
    );
  }

  console.log("");
  console.log("| Retained Heap | Metanui.Ui v2 | Spike baseline | vs Spike |");
  console.log("|---|---:|---:|---:|");

  for (const count of [1000, 10000]) {
    const v2Bytes = measureRetainedHeapBytes(count, 3);
    const v2Kb = v2Bytes / 1024;
    const spikeKb = baseline.heapKb[count]!;

    console.log(
      `| ${count.toLocaleString("en-US")} rows (post-GC) | ${fmtKb(v2Bytes)} (${(v2Bytes / count).toFixed(0)} B/row) | ${spikeKb.toFixed(1)} KB | ${fmtDelta(v2Kb, spikeKb)} |`,
    );
  }
};

try {
  runAll();
} finally {
  fakeDom.uninstall();
}
