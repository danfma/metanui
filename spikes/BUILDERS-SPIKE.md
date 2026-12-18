# Spike: MewUI/Flutter-like Widget Builders (`spike/widget-builders`, 2026-12-17)

> **Graduated to `Metanui.Ui` v2 & `Metanui.Ui.Web` v2:** The prototype evaluated here has been promoted into [`src/Metanui.Ui`](../src/Metanui.Ui/), [`src/Metanui.Ui.Web`](../src/Metanui.Ui.Web/), and [`bench/ui-mount/`](../bench/ui-mount/), replacing legacy HTML-DSL v1 and `Metanui.Ui.Generators`. The numbers below preserve the original pre-optimization spike vs. DSL v1 comparison.

## Goal

Validate replacing the HTML-centric `Render()` + Roslyn source-generator DSL with **deferred, mount-once widget builders** using MewUI instantiation syntax (`new VStack(spacing: 8).Padding(16).Children(...)`), reactive bindings over `IReadable<out T>` / `Signal<T>` / `Func<T>`, and **Web HTML escape hatches** via `HtmlElement`, `Html.Element(...)`, and `WebWidgetExtensions` (`.Html(...)`, `.HtmlInput(...)`, `.Attr(...)`, `.Style(...)`, `.Class(...)`, `.On(...)`).

## Architecture

1. **Reactive core (`src/Metanui.Reactive`):**
   - Added covariant `IReadable<out T>` (`Value`, `Peek()`) implemented by both `Signal<T>` and `Computed<T>`.
   - Covered by a new cross-platform scenario (`SignalAndComputedAssignCovariantlyToIReadable` in `SignalScenarios`).
2. **Platform-neutral widget builders (`spikes/Metanui.Spike.Builders/Core`):**
   - Builders (`VStack`, `HStack`, `Grid`, `Border`, `Label`, `Button`, `TextInput`, `Checkbox`, `Component`) are lightweight descriptors whose `Mount(MountContext)` runs **once** top-down when `WidgetApp.Mount(...)` attaches the tree.
   - Control-flow primitives live in `[NoContainer] Flow` as static functions (`using static Metanui.Spike.Builders.Core.Flow;` — `Empty()`, `Show(...)`, `For(...)`) backed by internal single-constructor `EmptyWidget`, `ShowWidget`, and `ForWidget<T, TKey>` classes, keeping platform control flow visually distinct from `new` widgets/components and enabling full C# generic inference on `For(...)`.
   - No Virtual DOM, no tree diffing, and **zero Roslyn source generators**: every widget mounts native elements and binds signals/computeds directly through `Bindings.Fused` (`Reactivity.Effect`).
   - `Component` composes widgets in `Build()` with zero wrapper elements (`Build().Mount(context)`).
   - Shared modifiers (`Padding`, `Margin`, `Width`, `Height`, `Fill`, `Background`, `Foreground`, `Visible`, `BindVisible`, `Row`, `Column`, `RowSpan`, `ColumnSpan`, `Align*`) live in `[NoContainer] WidgetModifiers` as generic extensions (`where T : ElementWidget`).
   - `ElementWidget` exposes `AddMountHook(Action<object>)` so platform packages can attach escape hatches without polluting `Core` with DOM types.
3. **Web renderer & HTML escape hatches (`spikes/Metanui.Spike.Builders/Web`):**
   - `DomWidgetRenderer : IWidgetRenderer` maps stacks to Flexbox, `Grid` (`Auto`/`*`/`2*`/px) to CSS Grid, `Border` to bordered `div`s, and `SetVisible` toggles `display: none` while saving/restoring prior `display` (`flex` / `grid`) via `data-metanui-display`.
   - Escape hatch 1 (raw/typed elements): `new HtmlElement("details")`, `Html.Element("video", el => ...)`, `Html.Element<HTMLCanvasElement>("canvas", canvas => ...)`.
   - Escape hatch 2 (extensions on standard widgets): `.Html(el => ...)`, `.HtmlInput(el => ...)`, `.Class(...)`, `.BindClass(...)`, `.Attr(...)`, `.BindAttr(...)`, `.Style(...)`, `.BindStyle(...)`, `.On(...)` in `[NoContainer] WebWidgetExtensions`.

## Ergonomics

- `new Widget(...)` constructor arguments cleanly separate structural parameters (`new VStack(spacing: 8)`, `new Grid(rows: "Auto, Auto", columns: "Auto, *", spacing: 8)`, `new Label("Counters")`, `new Counter($"#{entry.Id}")`) from fluent configuration (`.FontSize(20).Bold()`, `.Row(0).Column(1)`, `.BindText(...)`, `.Html(...)`), eliminating the "everything is chained functions" ambiguity without requiring `using` blocks or `[Ignore]` attributes.
- Combining MewUI-style single-source bindings (`.BindText(_count, n => $"In list: {n}")`, `.BindValue(signal)`, `.BindChecked(signal)`) with `Metanui.Reactive`'s multi-source lambdas (`.BindText(() => $"{ReadLabel()}: {count.Value}")`) works naturally in pure C# 15 with full IDE completion and refactorability.

## Verification & Bundle Comparison (Metano 5.1.1)

- **Build:** `dotnet build` succeeds with `0` warnings and `0` errors; `Metanui.Spike.Builders` transpiles to `targets/js/metanui-spike-builders/src` (40 TypeScript files).
- **Tests:**
  - `.NET`: `248` passing (`Metanui.Reactive.Tests` `148`, `Metanui.Ui.Generators.Tests` `61`, `Metanui.Ui.Tests` `39`).
  - `Bun`: `232` passing (`743` assertions across `13` files); `spikes/builders-web/builders.smoke.test.ts` covers two-way `TextInput.BindValue`, `Computed<int>` + converter in `Grid`, `Show`, keyed `For` state/identity/disposal with zero wrappers, `Checkbox.BindChecked` -> `Grid.BindVisible` (`display: grid` ↔ `display: none`), CSS Grid tracks/placement, HTML escape hatches (`.Html`, `.HtmlInput`, `HtmlElement`, `Html.Element<HTMLCanvasElement>`), and root disposal.
- **Bundle size (`bun build ./main.ts --target=browser --conditions=bun --minify`):**
  - `spikes/builders-web`: **87,835 B** minified / **21,465 B** gzip (257 modules; unminified `dist/main.js` 170.68 KB).
  - `samples/counter-web`: **79,004 B** minified / **20,773 B** gzip (247 modules).
  - Delta: **+8,831 B minified / +692 B gzip (+3.3%)**, while adding layout widgets (`VStack`, `HStack`, `Grid`, `Border`, `Checkbox`), `IWidgetRenderer`, and the Web escape hatches, and removing both Roslyn source generators.

## Metano 5.1.1 TypeScript Audit Findings

1. **Static overload binding & tree-shakeable `Flow`:** Call sites in `counter-app.ts`, `counter-list.ts`, and `counter.ts` resolve directly to specialized functions/overloads (`paddingAll<VStack>`, `bindTextSourceFormat<number>`, `bindValueSignal`, `showWhenThenOtherwise`, `for_SourceKeyItem<CounterEntry, number>`, `elementStringActionOfTElement<HTMLCanvasElement>`). Moving `Show`/`For`/`Empty` to `[NoContainer] Flow` with single-constructor internal classes (`ShowWidget`, `ForWidget`, `EmptyWidget`) eliminated the multi-constructor Symbol dispatchers and shaved ~3.2 KB minified (`91,035 B` → `87,835 B`, `21,861 B` → `21,465 B` gzip).
2. **Unused overload dispatchers still emitted (Metano #852):** Methods/functions with overloads (`Label.bindText`, `TextInput.bindValue`, `Flow.show`, `Flow.for_`, `WidgetModifiers.padding`, `Html.element`) still emit variadic `(...args)` runtime dispatchers referencing `IReadable$runtimeType` / `isType` / `isInt32`, even when all call sites bind statically. For `Flow` / `WidgetModifiers` / `Html` (`[NoContainer]`), unused module-level dispatchers can be tree-shaken; on classes (`Label`, `TextInput`) they remain in the class definition.
3. **Nullable value-type `.Value` emissions:** Every `.Value` read on `int?` / `bool?` after a `!= null` check still emits `?? throwError(new InvalidOperationException(...))` per access (`dom-widget-renderer.ts`, `element-widget.ts`). Using `is int v` pattern matching or sentinel values when hardening for production would trim `InvalidOperationException` checks from hot layout paths.
4. **`UnsafeCast<TElement>()`:** `Html.Element<HTMLCanvasElement>` emits `native as unknown as TElement` with zero runtime overhead.
5. **Mount hooks storage:** `ElementWidget._mountHooks` (`List<Action<object>>?`) uses `metano-runtime`'s `List` (adding `$c` version checks on iteration); a lightweight native array / single-vs-list slot could avoid pulling `List` for mount hooks if desired later.

## Open Questions for Productization

1. **Transient builder allocation on mount:** Measure large-list (`1k`/`10k` rows) mount benchmark against `Metanui.Ui` and SolidJS to confirm transient `Widget` object allocations stay within budget. *(Answered in Metrics below: +2.5% to +18.0% mount time and +0.2% to +0.3% retained heap on V8 — transient builders are collected.)*
2. **Static `Html` / `Css` ergonomics:** Decide whether common modifiers (`FontWeight`, `TextAlign`, `Spacing` on `Grid` row/col gaps, `ScrollView`, `WrapPanel`) should live in `Core` vs `WebWidgetExtensions`.
3. **Replacing `Metanui.Ui` / `Metanui.Ui.Generators`:** If this builder model becomes `Metanui.Ui` v2, `IWidgetRenderer` replaces `INodePort`, `Metanui.Ui.Generators` can be retired, and an `AvaloniaWidgetRenderer` can implement `IWidgetRenderer` directly against native Avalonia panels/controls.

## Metrics (2026-12-17, Metano 5.1.1)

Collected on macOS (Apple Silicon `arm64`), .NET SDK `11.0.101`, Bun `1.4.2` (JavaScriptCore), Node `v24.11.0` (V8), under interactive workstation load (`load averages: 5.07..7.56`; single runs for reactivity, multi-round medians for UI).

### 1. UI Mount, Update, Reconcile & Memory (`spikes/builders-web/bench.ts`)

Both harnesses mount the same `Counter` row (`div.counter` with `span`, `-1`, `+1`, `remove` buttons and a local `Signal<int>`) inside a keyed `For` region against `metanui-fake-dom` and `ManualFlushScheduler`.

#### Bun 1.4.2 (JSC) — load `5.07`

| Workload | DSL v1 (median, min..max) | Builders (median, min..max) | Builders vs DSL v1 |
|---|---:|---:|---:|
| mount 1,000 rows | 3.56 ms (3.21..6.62) | 4.00 ms (3.61..9.89) | +12.1% |
| mount 10,000 rows | 53.05 ms (52.31..53.25) | 57.77 ms (56.94..58.62) | +8.9% |
| update every 10th of 1,000 | 0.15 ms (0.10..0.24) | 0.20 ms (0.14..0.30) | +35.9% |
| update single row x1,000 | 0.17 ms (0.12..0.21) | 0.31 ms (0.26..0.39) | +78.3% |
| swap 2 rows (1 <-> 998 of 1,000) | 1.67 ms (1.63..1.80) | 1.70 ms (1.55..1.88) | +1.6% |
| append 1,000 rows (to 1,000) | 6.95 ms (3.07..7.80) | 7.62 ms (3.83..7.71) | +9.7% |
| remove 1 row (mid of 1,000) | 0.14 ms (0.11..0.16) | 0.14 ms (0.13..0.18) | +0.2% |
| clear 1,000 rows | 0.62 ms (0.58..0.76) | 0.61 ms (0.60..0.77) | -1.9% |
| dispose 1,000 rows | 0.57 ms (0.55..0.67) | 0.54 ms (0.52..0.62) | -5.3% |

| Retained Heap (JSC) | DSL v1 | Builders | Builders vs DSL v1 |
|---|---:|---:|---:|
| 1,000 rows (post-GC) | 13,727.8 KB (14,057 B/row) | 750.6 KB (769 B/row)* | -94.5%* |
| 10,000 rows (post-GC) | 137,307.7 KB (14,060 B/row) | 140,276.9 KB (14,364 B/row) | +2.2% |

*\*JSC `heapUsed` at 1,000 rows reflected heap-page reuse from the preceding DSL v1 measurement; 10,000 rows and V8 measurements show the true steady-state per-row footprint.*

#### Node v24.11.0 (V8) — load `5.22`

| Workload | DSL v1 (median, min..max) | Builders (median, min..max) | Builders vs DSL v1 |
|---|---:|---:|---:|
| mount 1,000 rows | 11.07 ms (10.66..11.58) | 13.06 ms (12.21..13.53) | +18.0% |
| mount 10,000 rows | 221.14 ms (209.00..225.41) | 226.63 ms (224.45..233.27) | +2.5% |
| update every 10th of 1,000 | 0.53 ms (0.45..0.62) | 0.69 ms (0.66..0.75) | +28.7% |
| update single row x1,000 | 1.45 ms (1.35..1.49) | 2.20 ms (1.99..2.41) | +51.7% |
| swap 2 rows (1 <-> 998 of 1,000) | 3.32 ms (3.24..3.48) | 3.54 ms (3.37..3.57) | +6.5% |
| append 1,000 rows (to 1,000) | 23.11 ms (22.83..23.47) | 24.61 ms (24.19..25.11) | +6.5% |
| remove 1 row (mid of 1,000) | 0.93 ms (0.89..1.09) | 0.89 ms (0.77..0.98) | -4.1% |
| clear 1,000 rows | 1.88 ms (1.81..2.14) | 1.90 ms (1.77..2.02) | +1.2% |
| dispose 1,000 rows | 1.73 ms (1.59..1.75) | 1.68 ms (1.56..1.73) | -2.5% |

| Retained Heap (V8) | DSL v1 | Builders | Builders vs DSL v1 |
|---|---:|---:|---:|
| 1,000 rows (post-GC) | 35,087.0 KB (35,929 B/row) | 35,180.0 KB (36,024 B/row) | +0.3% |
| 10,000 rows (post-GC) | 350,572.6 KB (35,899 B/row) | 351,210.0 KB (35,964 B/row) | +0.2% |

**Takeaways:**
- Transient `Widget` builders are fully reclaimed after mount (+0.2% to +0.3% retained heap on V8; +2.2% at 10k on JSC), and large-tree mount overhead is +2.5% (V8 10k) to +8.9% (JSC 10k).
- The `update single row x1,000` gap (+0.14 ms / +0.75 ms total over 1,000 clicks) comes from `Label` writing `span.textContent = value` (which allocates a new `#text` node in `fake-dom`) through `IWidgetRenderer` + `Counter.readLabel()`, whereas DSL v1 writes directly to `(text as Text).data` via `DomNodePort.setText`.

### 2. Bundle Size & Tree-Shaking (`spikes/builders-web/bench-bundle.ts`)

Measured with `Bun.build` (`target: "browser"`, `conditions: ["bun"]`) and Node `zlib` (`gzipSync` level 9, `brotliCompressSync`):

| Bundle | Modules | Unminified | Minified | Gzip (`zlib`) | Brotli |
|---|---:|---:|---:|---:|---:|
| DSL v1 full (`samples/counter-web/main.ts`) | 108 | 156,377 B | 79,004 B | 20,798 B | 18,703 B |
| Builders full (`spikes/builders-web/main.ts`) | 111 | 170,074 B | 87,835 B | 21,499 B | 19,106 B |
| DSL v1 minimal (`div-and-click.ts`) | 99 | 149,426 B | 75,249 B | 19,905 B | 17,829 B |
| Builders minimal (`spikes/builders-web/minimal.ts`) | 89 | 144,516 B | 73,467 B | 18,639 B | 16,629 B |

*(Using CLI `gzip -c`: Builders full `21,465 B` vs DSL v1 full `20,773 B`, `+692 B` / `+3.3%`.)*

Pre-minify input byte share from Bun's `metafile`:
- **Builders minimal (`VStack` + `Label` + `Button`):** `metano-runtime` 45 modules (`154,575 B`), `metanui-reactive` 25 (`69,647 B`), `metanui-spike-builders/core` 14 (`24,388 B`), `metanui-spike-builders/web` 4 (`13,269 B`). `ShowWidget`, `ForWidget`, `ListRegion`, `Grid`, `Border`, `Checkbox`, `TextInput`, `HtmlElement`, and `WebWidgetExtensions` are tree-shaken out — making Builders minimal **1,266 B gzip (-6.4%) smaller** than DSL v1 minimal (`View` class keeps `ListRegion`/`ShowRegion`).
- **Builders full (`CounterApp`):** `metano-runtime` 48 (`172,819 B`), `metanui-reactive` 25 (`69,647 B`), `metanui-spike-builders/core` 26 (`53,367 B`), `metanui-spike-builders/web` 6 (`19,978 B`), `metanui-spike-builders/sample` 5 (`9,299 B`).

### 3. Reactivity Core Benchmark (`scripts/bench-reactivity.sh`, Metano 5.1.1 + `IReadable<out T>`)

Harness correctness tests (`frameworks.test.ts`): **12/12 pass**. Times in ms (lower is better; single run on loaded Mac, `load 6.54..7.56`):

| Test | Bun 1.4.2 Metanui (ms) | vs Solid 2.0 | vs Alien | Node v24.11.0 Metanui (ms) | vs Solid 2.0 | vs Alien |
|---|---:|---:|---:|---:|---:|---:|
| createSignals | 2.03 | -64% | -68% | 1.74 | -84% | -75% |
| createComputations | 83.04 | -46% | -3% | 156.60 | -42% | +55% |
| updateSignals | 382.85 | -73% | -16% | 872.39 | -42% | +103% |
| avoidablePropagation | 72.45 | -74% | -11% | 173.96 | -50% | +29% |
| broadPropagation | 116.56 | -75% | -16% | 230.35 | -61% | +57% |
| deepPropagation | 41.32 | -74% | -8% | 71.95 | -63% | +50% |
| diamond | 90.52 | -73% | -9% | 151.88 | -62% | +19% |
| mux | 69.36 | -59% | -15% | 143.29 | -35% | +0% |
| repeatedObservers | 16.63 | -73% | -13% | 30.23 | -58% | -12% |
| triangle | 33.01 | -74% | +4% | 58.62 | -68% | +50% |
| unstable | 31.70 | -70% | +2% | 34.08 | -79% | -13% |
| molBench | 12.69 | -24% | +1% | 25.56 | -18% | +4% |
| cellx1000 | 5.11 | -71% | -14% | 49.04 | +110% | +692% |
| cellx2500 | 24.57 | -48% | -23% | 177.00 | +271% | +734% |
| 2-10x5 - lazy80% | 236.00 | -86% | -8% | 313.70 | -84% | -10% |
| 6-10x10 - dyn25% - lazy80% | 140.58 | -71% | -20% | 180.52 | -69% | -9% |
| 4-1000x12 - dyn5% | 289.58 | -64% | -35% | 443.88 | -64% | +1% |
| 25-1000x5 | 378.49 | -62% | -33% | 538.06 | -58% | -1% |
| 3-5x500 | 91.46 | -69% | -20% | 136.04 | -62% | +12% |
| 6-100x15 - dyn50% | 194.51 | -57% | -19% | 257.31 | -55% | +8% |

Adding `IReadable<out T>` caused zero regression on JSC (beats Solid 2.0 by 24%–86% everywhere and beats or ties Alien within +4%). On V8 with Metano 5.1.1 / Node v24.11.0, `createSignals` dropped to `1.74 ms` (-84% vs Solid 2.0, -75% vs Alien).

### 4. Code Footprint (non-blank, non-comment C# LOC)

- **Sample apps:**
  - DSL v1 (`samples/Metanui.Samples.Counter`): **118 LOC** across 5 files (`Counter.cs` 40, `CounterList.cs` 48, `CounterApp.cs` 22, `CounterEntry.cs` 5, `AssemblyInfo.cs` 3).
  - Builders (`spikes/Metanui.Spike.Builders/Sample`): **150 LOC** across 4 files (`Counter.cs` 46, `CounterList.cs` 60, `CounterApp.cs` 39, `CounterEntry.cs` 5) — while additionally showcasing `Checkbox`, `Grid` summary, `Computed<int>`, `Border`, `<details>`, and `<canvas>`.
- **Framework stack:**
  - DSL v1 (`src/Metanui.Ui` 510 LOC / 21 files + `src/Metanui.Ui.Web` 152 LOC / 14 files + `src/Metanui.Ui.Generators` 2,178 LOC / 30 files): **2,840 LOC across 65 files**.
  - Builders spike (`Core` 969 LOC / 27 files + `Web` 618 LOC / 16 files): **1,587 LOC across 43 files** (**-44.1% total code**), eliminating the entire `2,178 LOC` Roslyn source generator stack while providing 9 UI/layout primitives and Web escape hatches.
