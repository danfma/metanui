import { expect, test } from "bun:test";

// Minimal builder bundle (VStack + Label + Button) keeps only the widgets it uses and
// drops unused widget, region, modifier, and HTML escape-hatch modules plus Nullable throws.

type BuildResultWithMeta = {
  readonly success: boolean;
  readonly outputs: ReadonlyArray<{ text(): Promise<string> }>;
  readonly metafile?: {
    readonly inputs?: Record<string, unknown>;
  };
};

const unusedModuleSuffixes = [
  "metanui/ui/grid.ts",
  "metanui/ui/border.ts",
  "metanui/ui/checkbox.ts",
  "metanui/ui/text-input.ts",
  "metanui/ui/widget-modifiers.ts",
  "metanui/ui/regions/show-widget.ts",
  "metanui/ui/regions/for-widget.ts",
  "metanui/ui/regions/list-region.ts",
  "metanui/ui/regions/group-widget.ts",
  "metanui/ui/web/html-element.ts",
  "metanui/ui/web/html.ts",
  "metanui/ui/web/web-widget-extensions.ts",
];

const quoted = (word: string) => new RegExp(`["'\`]${word}["'\`]`);

test("a minimal builder bundle keeps VStack, Label, and Button while tree-shaking unused modules", async () => {
  const result = (await Bun.build({
    entrypoints: [`${import.meta.dir}/tree-shaking/minimal-builders.ts`],
    minify: true,
    conditions: ["bun"],
    metafile: true,
  } as Parameters<typeof Bun.build>[0])) as unknown as BuildResultWithMeta;

  expect(result.success).toBe(true);

  const bundle = await result.outputs[0]!.text();
  const inputs = Object.keys(result.metafile?.inputs ?? {}).map((p) => p.replaceAll("\\", "/"));

  expect(bundle).toMatch(quoted("flex"));
  expect(bundle).toMatch(quoted("span"));
  expect(bundle).toMatch(quoted("button"));
  expect(bundle).toMatch(quoted("click"));
  expect(bundle).not.toContain("Nullable object must have a value.");

  const leaked = unusedModuleSuffixes.filter((suffix) =>
    inputs.some((input) => input.endsWith(suffix)),
  );

  expect(leaked).toEqual([]);
});
