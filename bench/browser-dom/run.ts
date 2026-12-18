import { existsSync, readdirSync } from "node:fs";
import os from "node:os";
import path from "node:path";
import { type Browser, type Page, chromium } from "playwright-core";
import { median } from "../statistics.ts";
import { type AppName, type BundleMetric, buildAll, printBundleTable } from "./build.ts";

type WorkloadSpec = {
  readonly label: string;
  readonly warmups: number;
  readonly rounds: number;
  run(page: Page): Promise<number>;
};

type WorkloadStats = {
  readonly medianMs: number;
  readonly minMs: number;
  readonly maxMs: number;
};

const benchRoot = import.meta.dir;
const distRoot = path.join(benchRoot, "dist");
const verifyOnly = process.argv.includes("--verify-only");

const appList: ReadonlyArray<{ readonly name: AppName; readonly label: string }> = [
  { name: "vanilla", label: "Vanilla" },
  { name: "solid", label: "SolidJS" },
  { name: "metanui", label: "Metanui.Ui v2" },
];

const contentTypes: Record<string, string> = {
  ".html": "text/html; charset=utf-8",
  ".js": "text/javascript; charset=utf-8",
  ".css": "text/css; charset=utf-8",
};

function findPlaywrightHeadlessShell(): string | null {
  const cacheDirs = [
    path.join(os.homedir(), "Library/Caches/ms-playwright"),
    path.join(os.homedir(), ".cache/ms-playwright"),
  ];

  for (const cacheDir of cacheDirs) {
    if (!existsSync(cacheDir)) {
      continue;
    }

    const dirs = readdirSync(cacheDir)
      .filter((entry) => entry.startsWith("chromium_headless_shell-"))
      .sort()
      .reverse();

    for (const dir of dirs) {
      const candidates = [
        path.join(cacheDir, dir, "chrome-headless-shell-mac-arm64/chrome-headless-shell"),
        path.join(cacheDir, dir, "chrome-headless-shell-mac-x64/chrome-headless-shell"),
        path.join(cacheDir, dir, "chrome-headless-shell-linux/chrome-headless-shell"),
        path.join(cacheDir, dir, "chrome-headless-shell-linux-arm64/chrome-headless-shell"),
      ];

      for (const candidate of candidates) {
        if (existsSync(candidate)) {
          return candidate;
        }
      }
    }
  }

  return null;
}

function resolveChromiumPath(): string {
  if (process.env.CHROME_PATH !== undefined && existsSync(process.env.CHROME_PATH)) {
    return process.env.CHROME_PATH;
  }

  const cached = findPlaywrightHeadlessShell();

  if (cached !== null) {
    return cached;
  }

  const fallbacks = [
    "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
    "/usr/bin/chromium",
    "/usr/bin/chromium-browser",
    "/usr/bin/google-chrome",
  ];

  for (const candidate of fallbacks) {
    if (existsSync(candidate)) {
      return candidate;
    }
  }

  throw new Error("Could not find headless Chromium or Chrome executable.");
}

function assert(condition: boolean, message: string): void {
  if (!condition) {
    throw new Error(`Browser benchmark assertion failed: ${message}`);
  }
}

async function measureClick(page: Page, selector: string): Promise<number> {
  return page.evaluate(
    (targetSelector) =>
      new Promise<number>((resolve, reject) => {
        const target = document.querySelector<HTMLElement>(targetSelector);

        if (target === null) {
          reject(new Error(`Missing element matching ${targetSelector}`));

          return;
        }

        const start = performance.now();

        target.click();
        requestAnimationFrame(() => {
          setTimeout(() => {
            resolve(performance.now() - start);
          }, 0);
        });
      }),
    selector,
  );
}

async function measureNthRowButtonClick(
  page: Page,
  rowIndex: number,
  buttonClass: string,
): Promise<number> {
  return page.evaluate(
    ({ index, cls }) =>
      new Promise<number>((resolve, reject) => {
        const row = document.querySelectorAll("#tbody > .row")[index];
        const target = row?.querySelector<HTMLElement>(`button.${cls}`) ?? null;

        if (target === null) {
          reject(new Error(`Missing row button #${index} .${cls}`));

          return;
        }

        const start = performance.now();

        target.click();
        requestAnimationFrame(() => {
          setTimeout(() => {
            resolve(performance.now() - start);
          }, 0);
        });
      }),
    { index: rowIndex, cls: buttonClass },
  );
}

async function snapshotRows(page: Page, indices: readonly number[]) {
  return page.evaluate((picks) => {
    const rows = document.querySelectorAll("#tbody > .row");

    return {
      count: rows.length,
      samples: picks.map((index) => {
        const row = rows[index];

        return {
          index,
          id: row?.querySelector(".col-id")?.textContent ?? "",
          label: row?.querySelector(".col-label")?.textContent ?? "",
          selected: row?.classList.contains("danger") ?? false,
        };
      }),
    };
  }, indices);
}

const workloads: readonly WorkloadSpec[] = [
  {
    label: "create 1,000 rows",
    warmups: 2,
    rounds: 7,
    async run(page) {
      const elapsed = await measureClick(page, "#run");
      const snap = await snapshotRows(page, [0, 999]);

      assert(snap.count === 1000, "create 1k count");
      assert(snap.samples[0]!.id === "1" && snap.samples[0]!.label.length > 0, "row 0 populated");
      assert(snap.samples[1]!.id === "1000", "row 999 id is 1000");

      return elapsed;
    },
  },
  {
    label: "replace 1,000 rows",
    warmups: 2,
    rounds: 7,
    async run(page) {
      await measureClick(page, "#run");

      const before = await snapshotRows(page, [0]);
      const elapsed = await measureClick(page, "#run");
      const after = await snapshotRows(page, [0, 999]);

      assert(before.samples[0]!.id === "1", "initial run starts at 1");
      assert(after.count === 1000, "replace 1k count");
      assert(after.samples[0]!.id === "1001", "replaced row 0 id is 1001");
      assert(after.samples[1]!.id === "2000", "replaced row 999 id is 2000");

      return elapsed;
    },
  },
  {
    label: "update every 10th row (of 1,000)",
    warmups: 2,
    rounds: 7,
    async run(page) {
      await measureClick(page, "#run");

      const elapsed = await measureClick(page, "#update");
      const snap = await snapshotRows(page, [0, 1, 990]);

      assert(snap.samples[0]!.label.endsWith(" !!!"), "row 0 updated");
      assert(!snap.samples[1]!.label.endsWith(" !!!"), "row 1 unchanged");
      assert(snap.samples[2]!.label.endsWith(" !!!"), "row 990 updated");

      return elapsed;
    },
  },
  {
    label: "select row (of 1,000)",
    warmups: 2,
    rounds: 7,
    async run(page) {
      await measureClick(page, "#run");

      const elapsed = await measureNthRowButtonClick(page, 5, "col-label");
      const snap = await snapshotRows(page, [0, 5]);

      assert(!snap.samples[0]!.selected, "row 0 unselected");
      assert(snap.samples[1]!.selected, "row 5 selected");

      return elapsed;
    },
  },
  {
    label: "swap 2 rows (1 <-> 998 of 1,000)",
    warmups: 2,
    rounds: 7,
    async run(page) {
      await measureClick(page, "#run");

      const before = await snapshotRows(page, [1, 998]);
      const elapsed = await measureClick(page, "#swaprows");
      const after = await snapshotRows(page, [1, 998]);

      assert(after.count === 1000, "swap count");
      assert(after.samples[0]!.id === before.samples[1]!.id, "row 1 moved from 998");
      assert(after.samples[1]!.id === before.samples[0]!.id, "row 998 moved from 1");

      return elapsed;
    },
  },
  {
    label: "remove 1 row (of 1,000)",
    warmups: 2,
    rounds: 7,
    async run(page) {
      await measureClick(page, "#run");

      const before = await snapshotRows(page, [5, 6]);
      const elapsed = await measureNthRowButtonClick(page, 5, "col-remove");
      const after = await snapshotRows(page, [5]);

      assert(after.count === 999, "remove count");
      assert(after.samples[0]!.id === before.samples[1]!.id, "row 6 shifted to index 5");

      return elapsed;
    },
  },
  {
    label: "create 10,000 rows",
    warmups: 1,
    rounds: 5,
    async run(page) {
      const elapsed = await measureClick(page, "#runlots");
      const snap = await snapshotRows(page, [0, 9999]);

      assert(snap.count === 10000, "create 10k count");
      assert(snap.samples[1]!.id === "10000", "row 9999 id is 10000");

      return elapsed;
    },
  },
  {
    label: "append 1,000 rows (to 1,000)",
    warmups: 2,
    rounds: 7,
    async run(page) {
      await measureClick(page, "#run");

      const elapsed = await measureClick(page, "#add");
      const snap = await snapshotRows(page, [0, 1999]);

      assert(snap.count === 2000, "append count");
      assert(snap.samples[0]!.id === "1", "first row preserved");
      assert(snap.samples[1]!.id === "2000", "last row id is 2000");

      return elapsed;
    },
  },
  {
    label: "clear 1,000 rows",
    warmups: 2,
    rounds: 7,
    async run(page) {
      await measureClick(page, "#run");

      const elapsed = await measureClick(page, "#clear");
      const snap = await snapshotRows(page, []);

      assert(snap.count === 0, "clear count");

      return elapsed;
    },
  },
];

async function openFreshPage(browser: Browser, url: string): Promise<Page> {
  const page = await browser.newPage({ viewport: { width: 1280, height: 800 } });

  page.on("pageerror", (error) => {
    throw error;
  });

  await page.goto(url, { waitUntil: "domcontentloaded" });
  await page.waitForSelector("#run");

  return page;
}

async function runWorkload(
  browser: Browser,
  url: string,
  workload: WorkloadSpec,
): Promise<WorkloadStats> {
  const warmups = verifyOnly ? 0 : workload.warmups;
  const rounds = verifyOnly ? 1 : workload.rounds;

  for (let w = 0; w < warmups; w++) {
    const page = await openFreshPage(browser, url);

    try {
      await workload.run(page);
    } finally {
      await page.close();
    }
  }

  const samples: number[] = [];

  for (let r = 0; r < rounds; r++) {
    const page = await openFreshPage(browser, url);

    try {
      samples.push(await workload.run(page));
    } finally {
      await page.close();
    }
  }

  return {
    medianMs: median(samples),
    minMs: Math.min(...samples),
    maxMs: Math.max(...samples),
  };
}

async function measureHeapMb(
  browser: Browser,
  url: string,
): Promise<{ readonly readyMb: number; readonly rows1kMb: number; readonly rows10kMb: number }> {
  const page = await openFreshPage(browser, url);
  const cdp = await page.context().newCDPSession(page);

  try {
    await cdp.send("HeapProfiler.enable");

    const collectMb = async () => {
      await cdp.send("HeapProfiler.collectGarbage");
      await cdp.send("HeapProfiler.collectGarbage");

      const usage = await cdp.send("Runtime.getHeapUsage");

      return usage.usedSize / (1024 * 1024);
    };

    const readyMb = await collectMb();

    await measureClick(page, "#run");

    const rows1kMb = await collectMb();

    await measureClick(page, "#runlots");

    const rows10kMb = await collectMb();

    return { readyMb, rows1kMb, rows10kMb };
  } finally {
    await cdp.detach();
    await page.close();
  }
}

function fmtMs(stats: WorkloadStats): string {
  return `${stats.medianMs.toFixed(2)} ms`;
}

function fmtDelta(current: number, baseline: number): string {
  const pct = (current / baseline - 1) * 100;
  const sign = pct >= 0 ? "+" : "";

  return `${sign}${pct.toFixed(1)}%`;
}

function startStaticServer() {
  return Bun.serve({
    port: 0,
    async fetch(request) {
      const pathname = new URL(request.url).pathname;
      const relative = pathname.startsWith("/") ? pathname.slice(1) : pathname;
      const filePath = path.join(distRoot, relative);
      const file = Bun.file(filePath);

      if (!(await file.exists())) {
        return new Response("Not found", { status: 404 });
      }

      const ext = path.extname(filePath);

      return new Response(file, {
        headers: {
          "content-type": contentTypes[ext] ?? "application/octet-stream",
        },
      });
    },
  });
}

async function run(): Promise<void> {
  const bundleMetrics: BundleMetric[] = await buildAll();
  const executablePath = resolveChromiumPath();
  const server = startStaticServer();
  const browser = await chromium.launch({
    executablePath,
    headless: true,
    args: ["--js-flags=--expose-gc"],
  });

  try {
    const version = browser.version();

    console.log(`Browser: Chromium ${version} (${path.basename(executablePath)})`);
    console.log(`Mode: ${verifyOnly ? "verify-only (1 round)" : "full benchmark (7 rounds / 5 for 10k)"}`);
    console.log("");

    const results = new Map<string, Record<AppName, WorkloadStats>>();

    for (const workload of workloads) {
      const row: Partial<Record<AppName, WorkloadStats>> = {};

      for (const app of appList) {
        const url = `http://127.0.0.1:${server.port}/${app.name}/index.html`;

        row[app.name] = await runWorkload(browser, url, workload);
      }

      results.set(workload.label, row as Record<AppName, WorkloadStats>);
    }

    console.log("| Workload | Vanilla | SolidJS | Metanui.Ui v2 | Metanui vs Solid | Metanui vs Vanilla |");
    console.log("|---|---:|---:|---:|---:|---:|");

    for (const workload of workloads) {
      const row = results.get(workload.label)!;
      const v = row.vanilla;
      const s = row.solid;
      const m = row.metanui;

      console.log(
        `| ${workload.label} | ${fmtMs(v)} | ${fmtMs(s)} | ${fmtMs(m)} | ${fmtDelta(m.medianMs, s.medianMs)} | ${fmtDelta(m.medianMs, v.medianMs)} |`,
      );
    }

    if (!verifyOnly) {
      console.log("");
      console.log("| JS Heap (post-GC, CDP) | Vanilla | SolidJS | Metanui.Ui v2 | Metanui vs Solid |");
      console.log("|---|---:|---:|---:|---:|");

      const heapByApp: Partial<
        Record<AppName, { readonly readyMb: number; readonly rows1kMb: number; readonly rows10kMb: number }>
      > = {};

      for (const app of appList) {
        const url = `http://127.0.0.1:${server.port}/${app.name}/index.html`;

        heapByApp[app.name] = await measureHeapMb(browser, url);
      }

      const vH = heapByApp.vanilla!;
      const sH = heapByApp.solid!;
      const mH = heapByApp.metanui!;

      console.log(
        `| Ready (0 rows) | ${vH.readyMb.toFixed(2)} MB | ${sH.readyMb.toFixed(2)} MB | ${mH.readyMb.toFixed(2)} MB | ${fmtDelta(mH.readyMb, sH.readyMb)} |`,
      );
      console.log(
        `| After 1,000 rows | ${vH.rows1kMb.toFixed(2)} MB | ${sH.rows1kMb.toFixed(2)} MB | ${mH.rows1kMb.toFixed(2)} MB | ${fmtDelta(mH.rows1kMb, sH.rows1kMb)} |`,
      );
      console.log(
        `| After 10,000 rows | ${vH.rows10kMb.toFixed(2)} MB | ${sH.rows10kMb.toFixed(2)} MB | ${mH.rows10kMb.toFixed(2)} MB | ${fmtDelta(mH.rows10kMb, sH.rows10kMb)} |`,
      );
    }

    console.log("");
    printBundleTable(bundleMetrics);
  } finally {
    await browser.close();
    server.stop(true);
  }
}

await run();
