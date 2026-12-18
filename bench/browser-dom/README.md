# Real-Browser DOM Benchmark (`Metanui.Ui` v2 vs SolidJS vs Vanilla)

Measures real Chromium frame latency (click → microtask/signal flush → style → layout → paint via `requestAnimationFrame` + `setTimeout(..., 0)`), post-GC JS heap (Chromium CDP `HeapProfiler.collectGarbage` + `Runtime.getHeapUsage`), and minified/gzip/brotli browser bundle sizes across the 9 keyed `js-framework-benchmark` workloads.

## Implementations

- **Vanilla ([`apps/vanilla/main.ts`](./apps/vanilla/main.ts)):** keyed DOM manipulation with `DocumentFragment` batching, O(1) label/selection updates, direct `insertBefore` swaps, and delegated clicks.
- **SolidJS ([`apps/solid/main.tsx`](./apps/solid/main.tsx)):** compiled via `@babel/core` + `babel-preset-solid` (`solid-js` `1.9.7`), using keyed `<For>`, `batch`, and `createSelector` for row selection.
- **`Metanui.Ui` v2 ([`bench/Metanui.Bench.Browser`](../Metanui.Bench.Browser)):** authored in C# 15 with `VStack`, `HStack`, `Label`, `Button`, `For`, and `WebWidgetExtensions` (`.BindClass`, `.Class`, `.Attr`), transpiled to TypeScript by Metano `5.1.1`.

### Apples-to-apples differences

- **Selection:** SolidJS uses `createSelector` (`O(1)` updates on the previous and newly selected rows), and Vanilla toggles the two row elements directly; `Metanui.Ui` v2 currently binds `_selected.Value == row.Id` per row (`O(N)` evaluations per selection change) because a keyed `Selector` primitive is not yet in `Metanui.Reactive` / `Metanui.Ui`.
- **Swaps:** `Metanui.Ui` v2 (`ListRegion.Arrange`) currently moves every item out of order during a full reverse scan without a small-move / LIS fast-path, so swapping indices `1` and `998` repositions ~996 intermediate rows.
- **Container styles:** `HStack`/`VStack` apply inline `display: flex; flex-direction; gap` styles via `DomWidgetRenderer`, whereas Vanilla and SolidJS rely on CSS classes alone.

## Results (2026-12-18)

Measured on **Apple M1 Pro** (macOS `26.7.3` `arm64`), **Chromium `160.0.8195.19`** (`chrome-headless-shell`), **Bun `1.4.2`**, **Metano `5.1.1`**, **SolidJS `1.9.7`** (`7` measured rounds + `2` warmups per workload; `5` + `1` for `create 10,000 rows`, each round on a fresh page).

### Frame Latency (click → paint median)

| Workload | Vanilla | SolidJS | Metanui.Ui v2 | Metanui vs Solid | Metanui vs Vanilla |
|---|---:|---:|---:|---:|---:|
| create 1,000 rows | 19.10 ms | 18.10 ms | 23.40 ms | +29.3% | +22.5% |
| replace 1,000 rows | 15.70 ms | 31.10 ms | 20.90 ms | -32.8% | +33.1% |
| update every 10th row (of 1,000) | 2.20 ms | 4.30 ms | 4.70 ms | +9.3% | +113.6% |
| select row (of 1,000) | 0.90 ms | 1.10 ms | 2.60 ms | +136.4% | +188.9% |
| swap 2 rows (1 <-> 998 of 1,000) | 1.60 ms | 2.20 ms | 14.50 ms | +559.1% | +806.3% |
| remove 1 row (of 1,000) | 3.10 ms | 3.50 ms | 4.40 ms | +25.7% | +41.9% |
| create 10,000 rows | 159.60 ms | 148.50 ms | 169.80 ms | +14.3% | +6.4% |
| append 1,000 rows (to 1,000) | 15.10 ms | 32.70 ms | 18.90 ms | -42.2% | +25.2% |
| clear 1,000 rows | 1.40 ms | 2.20 ms | 3.50 ms | +59.1% | +150.0% |

### JS Heap (post-GC via CDP)

| Checkpoint | Vanilla | SolidJS | Metanui.Ui v2 | Metanui vs Solid |
|---|---:|---:|---:|---:|
| Ready (0 rows) | 1.78 MB | 1.82 MB | 1.99 MB | +9.2% |
| After 1,000 rows | 2.14 MB | 3.26 MB | 3.32 MB | +2.1% |
| After 10,000 rows | 4.24 MB | 14.17 MB | 13.03 MB | -8.0% |

### Browser Bundle Size (`Bun.build` + `zlib`)

| App | Modules | Unminified | Minified | Gzip | Brotli |
|---|---:|---:|---:|---:|---:|
| Vanilla | 2 | 5,622 B | 2,946 B | 1,225 B | 1,097 B |
| SolidJS | 4 | 42,094 B | 19,761 B | 7,784 B | 6,988 B |
| Metanui.Ui v2 | 101 | 157,819 B | 80,416 B | 20,647 B | 18,453 B |

## Commands

```sh
dotnet build bench/Metanui.Bench.Browser/Metanui.Bench.Browser.csproj
bun install
bun run --cwd bench/browser-dom build    # build bundles and print bundle table
bun run --cwd bench/browser-dom test     # 1-round DOM correctness verification in Chromium
bun run --cwd bench/browser-dom bench    # full timing, CDP heap, and bundle run
```
