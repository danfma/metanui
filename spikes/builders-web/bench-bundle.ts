import { brotliCompressSync, gzipSync } from "node:zlib";
import path from "node:path";

type BundleTarget = {
  readonly label: string;
  readonly entry: string;
};

type MetaInput = {
  readonly bytes?: number;
};

type BuildResultWithMeta = {
  readonly success: boolean;
  readonly logs: ReadonlyArray<{ readonly message?: string }>;
  readonly outputs: ReadonlyArray<{ arrayBuffer(): Promise<ArrayBuffer> }>;
  readonly metafile?: {
    readonly inputs?: Record<string, MetaInput>;
  };
};

const repoRoot = path.resolve(import.meta.dir, "../..");

const targets: readonly BundleTarget[] = [
  {
    label: "DSL v1 (samples/counter-web/main.ts)",
    entry: path.join(repoRoot, "samples/counter-web/main.ts"),
  },
  {
    label: "Builders (spikes/builders-web/main.ts)",
    entry: path.join(repoRoot, "spikes/builders-web/main.ts"),
  },
  {
    label: "DSL v1 minimal (div-and-click.ts)",
    entry: path.join(repoRoot, "tests/js/ui-web/tree-shaking/div-and-click.ts"),
  },
  {
    label: "Builders minimal (spikes/builders-web/minimal.ts)",
    entry: path.join(repoRoot, "spikes/builders-web/minimal.ts"),
  },
];

const classifyPackage = (inputPath: string): string => {
  const normalized = inputPath.replaceAll("\\", "/");
  const marker = "targets/js/";
  const idx = normalized.indexOf(marker);

  if (idx >= 0) {
    const rest = normalized.slice(idx + marker.length);
    const pkg = rest.split("/")[0] ?? "unknown";

    if (pkg === "metanui-spike-builders") {
      if (rest.includes("/builders/core/")) {
        return "metanui-spike-builders/core";
      }

      if (rest.includes("/builders/web/")) {
        return "metanui-spike-builders/web";
      }

      if (rest.includes("/builders/sample/")) {
        return "metanui-spike-builders/sample";
      }
    }

    return pkg;
  }

  if (normalized.includes("metano-runtime")) {
    return "metano-runtime";
  }

  return "entry/other";
};

const measureTarget = async (target: BundleTarget) => {
  const rawBuild = await Bun.build({
    entrypoints: [target.entry],
    target: "browser",
    conditions: ["bun"],
    minify: false,
  });

  if (!rawBuild.success) {
    throw new Error(`Unminified build failed for ${target.label}`);
  }

  const minBuild = (await Bun.build({
    entrypoints: [target.entry],
    target: "browser",
    conditions: ["bun"],
    minify: true,
    metafile: true,
  } as Parameters<typeof Bun.build>[0])) as unknown as BuildResultWithMeta;

  if (!minBuild.success) {
    throw new Error(`Minified build failed for ${target.label}`);
  }

  const rawBytes = new Uint8Array(await rawBuild.outputs[0]!.arrayBuffer());
  const minBytes = new Uint8Array(await minBuild.outputs[0]!.arrayBuffer());
  const gzipBytes = gzipSync(minBytes, { level: 9 }).byteLength;
  const brotliBytes = brotliCompressSync(minBytes).byteLength;

  const inputs = minBuild.metafile?.inputs ?? {};
  const moduleCount = Object.keys(inputs).length;
  const byPackage = new Map<string, { files: number; bytes: number }>();

  for (const [filePath, info] of Object.entries(inputs)) {
    const bucket = classifyPackage(filePath);
    const current = byPackage.get(bucket) ?? { files: 0, bytes: 0 };

    current.files += 1;
    current.bytes += info.bytes ?? 0;
    byPackage.set(bucket, current);
  }

  return {
    label: target.label,
    rawBytes: rawBytes.byteLength,
    minBytes: minBytes.byteLength,
    gzipBytes,
    brotliBytes,
    moduleCount,
    byPackage,
  };
};

const run = async () => {
  const results = [];

  for (const target of targets) {
    results.push(await measureTarget(target));
  }

  console.log("| Bundle | Modules | Unminified | Minified | Gzip | Brotli |");
  console.log("|---|---:|---:|---:|---:|---:|");

  for (const r of results) {
    console.log(
      `| ${r.label} | ${r.moduleCount} | ${r.rawBytes} B | ${r.minBytes} B | ${r.gzipBytes} B | ${r.brotliBytes} B |`,
    );
  }

  for (const r of results) {
    console.log("");
    console.log(`### Input share: ${r.label}`);
    console.log("| Package | Modules | Pre-minify input bytes |");
    console.log("|---|---:|---:|");

    const sorted = [...r.byPackage.entries()].sort((a, b) => b[1].bytes - a[1].bytes);

    for (const [pkg, stat] of sorted) {
      console.log(`| ${pkg} | ${stat.files} | ${stat.bytes} B |`);
    }
  }
};

await run();
