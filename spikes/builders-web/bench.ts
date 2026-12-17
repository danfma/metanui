import { List, type IReadOnlyList } from "metano-runtime/system/collections";
import type { IDisposable } from "metano-runtime";
import { ManualFlushScheduler, Reactivity, type Signal } from "metanui-reactive/metanui/reactive";
import { Counter as DslCounter, CounterEntry as DslEntry } from "metanui-samples-counter/metanui/samples/counter";
import {
  CounterEntry as BuilderEntry,
  Counter as BuilderCounter,
} from "metanui-spike-builders/metanui/spike/builders/sample";
import { for_SourceKeyItem, WidgetApp } from "metanui-spike-builders/metanui/spike/builders/core";
import { DomWidgetRenderer } from "metanui-spike-builders/metanui/spike/builders/web";
import { Prop, View } from "metanui-ui/metanui/ui";
import { DomNodePort } from "metanui-ui-web/metanui/ui/web";
import { type FakeNode, installFakeDocument } from "metanui-fake-dom";
import { median } from "../../bench/statistics.ts";

type Stats = {
  readonly medianMs: number;
  readonly minMs: number;
  readonly maxMs: number;
};

type FrameworkHarness = {
  readonly name: string;
  mountList(count: number): MountedList;
};

type MountedList = {
  readonly container: FakeNode;
  setRows(entries: unknown[]): void;
  getRows(): FakeNode[];
  dispose(): void;
};

const fakeDom = installFakeDocument();
const removeNoop = () => {};

const forceGc = () => {
  const bunHost = globalThis as { Bun?: { gc(sync: boolean): void }; gc?: () => void };

  if (bunHost.Bun !== undefined) {
    bunHost.Bun.gc(true);

    return;
  }

  bunHost.gc?.();
};

const assert = (condition: boolean, message: string) => {
  if (!condition) {
    throw new Error(`Benchmark assertion failed: ${message}`);
  }
};

const runtimeLabel = (): string => {
  const host = globalThis as { Bun?: { version: string } };

  if (host.Bun !== undefined) {
    return `Bun ${host.Bun.version} (JSC)`;
  }

  return `Node ${process.version} (V8)`;
};

const makeDslHarness = (): FrameworkHarness => {
  const port = new DomNodePort();

  return {
    name: "DSL v1",

    mountList(count: number): MountedList {
      const container = fakeDom.document.createElement("div");
      const raw: DslEntry[] = [];

      for (let index = 1; index <= count; index++) {
        raw.push(new DslEntry(index));
      }

      const entries: Signal<IReadOnlyList<DslEntry>> = Reactivity.signal<IReadOnlyList<DslEntry>>(
        List.adopt<DslEntry>(raw, { fixedSize: true }),
      );

      const handle: IDisposable = View.render(
        () => {
          View.forItemsKeyRender<DslEntry, number>(
            () => entries.value,
            (entry: DslEntry) => entry.id,
            (entry: DslEntry) => {
              DslCounter.createBuild((counter: DslCounter) => {
                counter.label = Prop.__implicitFromT(`#${entry.id}`);
                counter.onRemove = removeNoop;
              });
            },
          );
        },
        container as unknown as Object,
        port,
      );

      return {
        container,

        setRows(next: unknown[]) {
          entries.value = List.adopt<DslEntry>(next as DslEntry[], { fixedSize: true });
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
    },
  };
};

const makeBuildersHarness = (): FrameworkHarness => {
  const renderer = new DomWidgetRenderer();

  return {
    name: "Builders",

    mountList(count: number): MountedList {
      const container = fakeDom.document.createElement("div");
      const raw: BuilderEntry[] = [];

      for (let index = 1; index <= count; index++) {
        raw.push(new BuilderEntry(index));
      }

      const entries: Signal<IReadOnlyList<BuilderEntry>> = Reactivity.signal<IReadOnlyList<BuilderEntry>>(
        List.adopt<BuilderEntry>(raw, { fixedSize: true }),
      );

      const root = for_SourceKeyItem<BuilderEntry, number>(
        entries,
        (entry: BuilderEntry) => entry.id,
        (entry: BuilderEntry) => new BuilderCounter(`#${entry.id}`).onRemove(removeNoop),
      );

      const handle: IDisposable = WidgetApp.mount(root, container as unknown as Object, renderer);

      return {
        container,

        setRows(next: unknown[]) {
          entries.value = List.adopt<BuilderEntry>(next as BuilderEntry[], { fixedSize: true });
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
    },
  };
};

const summarize = (samples: readonly number[]): Stats => ({
  medianMs: median(samples),
  minMs: Math.min(...samples),
  maxMs: Math.max(...samples),
});

const measurePair = (
  warmups: number,
  rounds: number,
  dslFn: () => number,
  buildersFn: () => number,
): { dsl: Stats; builders: Stats } => {
  for (let w = 0; w < warmups; w++) {
    dslFn();
    buildersFn();
  }

  const dslSamples: number[] = [];
  const builderSamples: number[] = [];

  for (let r = 0; r < rounds; r++) {
    forceGc();
    dslSamples.push(dslFn());
    forceGc();
    builderSamples.push(buildersFn());
  }

  return {
    dsl: summarize(dslSamples),
    builders: summarize(builderSamples),
  };
};

const createEntries = (harnessName: string, startId: number, count: number): unknown[] => {
  const result: unknown[] = [];

  for (let offset = 0; offset < count; offset++) {
    const id = startId + offset;

    result.push(harnessName === "DSL v1" ? new DslEntry(id) : new BuilderEntry(id));
  }

  return result;
};

const benchMount = (harness: FrameworkHarness, count: number): number => {
  const t0 = performance.now();
  const mounted = harness.mountList(count);
  const elapsed = performance.now() - t0;

  assert(mounted.getRows().length === count, `${harness.name} mount ${count}`);
  mounted.dispose();

  return elapsed;
};

const benchUpdateEvery10th = (harness: FrameworkHarness, count: number): number => {
  const mounted = harness.mountList(count);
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

  assert(rows[0]!.childNodes[0]!.textContent === "#1: 1", `${harness.name} row 0 updated`);
  assert(rows[1]!.childNodes[0]!.textContent === "#2: 0", `${harness.name} row 1 unchanged`);
  assert(rows[990]!.childNodes[0]!.textContent === "#991: 1", `${harness.name} row 990 updated`);

  mounted.dispose();

  return elapsed;
};

const benchSingleRowClicks = (harness: FrameworkHarness, clicks: number): number => {
  const mounted = harness.mountList(100);
  const rows = mounted.getRows();
  const plusButton = rows[0]!.childNodes[2]!;
  const labelNode = rows[0]!.childNodes[0]!;

  const t0 = performance.now();

  for (let step = 0; step < clicks; step++) {
    plusButton.dispatch("click");
    Reactivity.flush();
  }

  const elapsed = performance.now() - t0;

  assert(labelNode.textContent === `#1: ${clicks}`, `${harness.name} clicked ${clicks} times`);
  mounted.dispose();

  return elapsed;
};

const benchSwap = (harness: FrameworkHarness, count: number): number => {
  const mounted = harness.mountList(count);
  const base = createEntries(harness.name, 1, count);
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

  assert(afterRows[1] === row998, `${harness.name} swap index 1`);
  assert(afterRows[count - 2] === row1, `${harness.name} swap index 998`);

  mounted.dispose();

  return elapsed;
};

const benchAppend = (harness: FrameworkHarness, initialCount: number, appendCount: number): number => {
  const mounted = harness.mountList(initialCount);
  const base = createEntries(harness.name, 1, initialCount);
  const appended = [...base, ...createEntries(harness.name, initialCount + 1, appendCount)];
  const firstRow = mounted.getRows()[0]!;

  const t0 = performance.now();
  mounted.setRows(appended);
  const elapsed = performance.now() - t0;
  const afterRows = mounted.getRows();

  assert(afterRows.length === initialCount + appendCount, `${harness.name} append length`);
  assert(afterRows[0] === firstRow, `${harness.name} append keeps existing node`);

  mounted.dispose();

  return elapsed;
};

const benchRemoveMiddle = (harness: FrameworkHarness, count: number): number => {
  const mounted = harness.mountList(count);
  const base = createEntries(harness.name, 1, count);
  const middleIndex = Math.floor(count / 2);
  const next = [...base.slice(0, middleIndex), ...base.slice(middleIndex + 1)];
  const removedRow = mounted.getRows()[middleIndex]!;

  const t0 = performance.now();
  mounted.setRows(next);
  const elapsed = performance.now() - t0;

  assert(mounted.getRows().length === count - 1, `${harness.name} remove middle length`);
  assert(removedRow.parentNode === null, `${harness.name} removed row detached`);

  mounted.dispose();

  return elapsed;
};

const benchClear = (harness: FrameworkHarness, count: number): number => {
  const mounted = harness.mountList(count);

  const t0 = performance.now();
  mounted.setRows([]);
  const elapsed = performance.now() - t0;

  assert(mounted.getRows().length === 0, `${harness.name} clear`);
  mounted.dispose();

  return elapsed;
};

const benchDispose = (harness: FrameworkHarness, count: number): number => {
  const mounted = harness.mountList(count);

  const t0 = performance.now();
  mounted.dispose();
  const elapsed = performance.now() - t0;

  assert(mounted.getRows().length === 0, `${harness.name} dispose`);

  return elapsed;
};

const measureRetainedHeapBytes = (harness: FrameworkHarness, count: number, rounds: number): number => {
  // Warm up once before measuring heap deltas.
  harness.mountList(count).dispose();
  forceGc();

  const deltas: number[] = [];

  for (let round = 0; round < rounds; round++) {
    forceGc();

    const before = process.memoryUsage().heapUsed;
    const mounted = harness.mountList(count);

    forceGc();

    const after = process.memoryUsage().heapUsed;

    assert(mounted.getRows().length === count, `${harness.name} heap check`);
    deltas.push(after - before);
    mounted.dispose();
    forceGc();
  }

  return median(deltas);
};

const fmtMs = (stats: Stats): string =>
  `${stats.medianMs.toFixed(2)} ms (${stats.minMs.toFixed(2)}..${stats.maxMs.toFixed(2)})`;

const fmtDelta = (buildersValue: number, dslValue: number): string => {
  const pct = ((buildersValue / dslValue) - 1) * 100;
  const sign = pct >= 0 ? "+" : "";

  return `${sign}${pct.toFixed(1)}%`;
};

const fmtKb = (bytes: number): string => `${(bytes / 1024).toFixed(1)} KB`;

const runAll = () => {
  Reactivity.useScheduler(new ManualFlushScheduler());

  const dsl = makeDslHarness();
  const builders = makeBuildersHarness();

  console.log(`Runtime: ${runtimeLabel()}`);
  console.log("");
  console.log("| Workload | DSL v1 (median, min..max) | Builders (median, min..max) | Builders vs DSL v1 |");
  console.log("|---|---:|---:|---:|");

  const workloads: Array<{
    readonly label: string;
    readonly warmups: number;
    readonly rounds: number;
    readonly run: (h: FrameworkHarness) => number;
  }> = [
    { label: "mount 1,000 rows", warmups: 2, rounds: 7, run: (h) => benchMount(h, 1000) },
    { label: "mount 10,000 rows", warmups: 1, rounds: 3, run: (h) => benchMount(h, 10000) },
    {
      label: "update every 10th of 1,000",
      warmups: 2,
      rounds: 7,
      run: (h) => benchUpdateEvery10th(h, 1000),
    },
    {
      label: "update single row x1,000",
      warmups: 2,
      rounds: 5,
      run: (h) => benchSingleRowClicks(h, 1000),
    },
    { label: "swap 2 rows (1 <-> 998 of 1,000)", warmups: 2, rounds: 7, run: (h) => benchSwap(h, 1000) },
    {
      label: "append 1,000 rows (to 1,000)",
      warmups: 1,
      rounds: 5,
      run: (h) => benchAppend(h, 1000, 1000),
    },
    {
      label: "remove 1 row (mid of 1,000)",
      warmups: 2,
      rounds: 7,
      run: (h) => benchRemoveMiddle(h, 1000),
    },
    { label: "clear 1,000 rows", warmups: 1, rounds: 5, run: (h) => benchClear(h, 1000) },
    { label: "dispose 1,000 rows", warmups: 1, rounds: 5, run: (h) => benchDispose(h, 1000) },
  ];

  for (const workload of workloads) {
    const result = measurePair(
      workload.warmups,
      workload.rounds,
      () => workload.run(dsl),
      () => workload.run(builders),
    );

    console.log(
      `| ${workload.label} | ${fmtMs(result.dsl)} | ${fmtMs(result.builders)} | ${fmtDelta(result.builders.medianMs, result.dsl.medianMs)} |`,
    );
  }

  console.log("");
  console.log("| Retained Heap | DSL v1 | Builders | Builders vs DSL v1 |");
  console.log("|---|---:|---:|---:|");

  for (const count of [1000, 10000]) {
    const dslBytes = measureRetainedHeapBytes(dsl, count, 3);
    const builderBytes = measureRetainedHeapBytes(builders, count, 3);

    console.log(
      `| ${count.toLocaleString("en-US")} rows (post-GC) | ${fmtKb(dslBytes)} (${(dslBytes / count).toFixed(0)} B/row) | ${fmtKb(builderBytes)} (${(builderBytes / count).toFixed(0)} B/row) | ${fmtDelta(builderBytes, dslBytes)} |`,
    );
  }
};

try {
  runAll();
} finally {
  fakeDom.uninstall();
}
