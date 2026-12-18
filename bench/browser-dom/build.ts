import { transformFileAsync } from "@babel/core";
import presetTypescript from "@babel/preset-typescript";
import type { BunPlugin } from "bun";
import solidPreset from "babel-preset-solid";
import { mkdir, writeFile } from "node:fs/promises";
import path from "node:path";
import { brotliCompressSync, gzipSync } from "node:zlib";

export type AppName = "vanilla" | "solid" | "metanui";

export type BundleMetric = {
  readonly name: AppName;
  readonly label: string;
  readonly modules: number;
  readonly unminifiedBytes: number;
  readonly minifiedBytes: number;
  readonly gzipBytes: number;
  readonly brotliBytes: number;
};

type BuildTarget = {
  readonly name: AppName;
  readonly label: string;
  readonly entry: string;
};

type BuildResultWithMeta = {
  readonly success: boolean;
  readonly logs: ReadonlyArray<{ readonly message?: string }>;
  readonly outputs: ReadonlyArray<{ arrayBuffer(): Promise<ArrayBuffer> }>;
  readonly metafile?: {
    readonly inputs?: Record<string, unknown>;
  };
};

const benchRoot = import.meta.dir;
const distRoot = path.join(benchRoot, "dist");

const targets: readonly BuildTarget[] = [
  { name: "vanilla", label: "Vanilla", entry: path.join(benchRoot, "apps/vanilla/main.ts") },
  { name: "solid", label: "SolidJS", entry: path.join(benchRoot, "apps/solid/main.tsx") },
  { name: "metanui", label: "Metanui.Ui v2", entry: path.join(benchRoot, "apps/metanui/main.ts") },
];

const solidPlugin: BunPlugin = {
  name: "solid-jsx",
  setup(build) {
    build.onLoad({ filter: /\.tsx$/ }, async (args) => {
      const compiled = await transformFileAsync(args.path, {
        filename: args.path,
        presets: [
          solidPreset,
          [presetTypescript, { isTSX: true, allExtensions: true }],
        ],
      });

      return {
        contents: compiled?.code ?? "",
        loader: "js",
      };
    });
  },
};

function renderIndexHtml(title: string): string {
  return `<!doctype html>
<html lang="en">
  <head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>${title}</title>
    <link rel="stylesheet" href="./styles.css" />
  </head>
  <body>
    <div id="app"></div>
    <script type="module" src="./main.js"></script>
  </body>
</html>
`;
}

async function buildTarget(target: BuildTarget, sharedCss: string): Promise<BundleMetric> {
  const outDir = path.join(distRoot, target.name);

  await mkdir(outDir, { recursive: true });

  const plugins = target.name === "solid" ? [solidPlugin] : [];

  const rawBuild = await Bun.build({
    entrypoints: [target.entry],
    target: "browser",
    conditions: ["bun"],
    minify: false,
    plugins,
  });

  if (!rawBuild.success) {
    throw new Error(`Unminified build failed for ${target.label}`);
  }

  const minBuild = (await Bun.build({
    entrypoints: [target.entry],
    outdir: outDir,
    naming: "main.js",
    target: "browser",
    conditions: ["bun"],
    minify: true,
    metafile: true,
    plugins,
  } as Parameters<typeof Bun.build>[0])) as unknown as BuildResultWithMeta;

  if (!minBuild.success) {
    throw new Error(`Minified build failed for ${target.label}`);
  }

  await writeFile(path.join(outDir, "styles.css"), sharedCss, "utf8");
  await writeFile(path.join(outDir, "index.html"), renderIndexHtml(`Benchmark - ${target.label}`), "utf8");

  const rawBytes = new Uint8Array(await rawBuild.outputs[0]!.arrayBuffer());
  const minBytes = new Uint8Array(await minBuild.outputs[0]!.arrayBuffer());
  const modules = Object.keys(minBuild.metafile?.inputs ?? {}).length;

  return {
    name: target.name,
    label: target.label,
    modules,
    unminifiedBytes: rawBytes.byteLength,
    minifiedBytes: minBytes.byteLength,
    gzipBytes: gzipSync(minBytes, { level: 9 }).byteLength,
    brotliBytes: brotliCompressSync(minBytes).byteLength,
  };
}

export async function buildAll(): Promise<BundleMetric[]> {
  const sharedCss = await Bun.file(path.join(benchRoot, "shared/styles.css")).text();
  const metrics: BundleMetric[] = [];

  for (const target of targets) {
    metrics.push(await buildTarget(target, sharedCss));
  }

  return metrics;
}

export function printBundleTable(metrics: readonly BundleMetric[]): void {
  console.log("| App | Modules | Unminified | Minified | Gzip | Brotli |");
  console.log("|---|---:|---:|---:|---:|---:|");

  for (const metric of metrics) {
    console.log(
      `| ${metric.label} | ${metric.modules} | ${metric.unminifiedBytes} B | ${metric.minifiedBytes} B | ${metric.gzipBytes} B | ${metric.brotliBytes} B |`,
    );
  }
}

if (import.meta.main) {
  const metrics = await buildAll();

  printBundleTable(metrics);
}
