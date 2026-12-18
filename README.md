# Metanui

A UI toolkit experiment in C# 15 / .NET 11: a fine-grained reactive core (signals, computeds, effects,
ownership; SolidJS-style, no virtual DOM) paired with MewUI/Flutter-style deferred widget builders and
platform renderers. On .NET they run natively; for the web they are transpiled to TypeScript by
[Metano](https://github.com/danfma/metano).

**Status: `Metanui.Ui` v2, `Metanui.Ui.Web` v2, and `Metanui.Ui.Avalonia` active (2026-12-18, Metano 5.1.1, Avalonia 12.2.2).** The deferred
widget builders (`VStack`, `HStack`, `Grid`, `Border`, `Label`, `Button`, `TextInput`, `Checkbox`),
`Flow` control-flow functions (`Show`, `For`, `Group`, `Empty`), and `IWidgetRenderer` now run across
Web DOM (`DomWidgetRenderer` + HTML escape hatches) and .NET desktop (`AvaloniaWidgetRenderer` +
`AvaloniaDispatcherScheduler`), retiring HTML-DSL v1 and `Metanui.Ui.Generators`.

## Architecture overview

- **Typed UI blocks instead of HTML-in-C# markup.** Typed widget builders (`new VStack(spacing: 8).Padding(16).Children(...)`)
  paired with static `Flow` functions (`Show`, `For`, `Group`, `Empty`) author cleanly in plain C# 15
  with full IDE completion and zero source generation.
- **A genuinely platform-neutral renderer port.** `IWidgetRenderer` exposes high-level layout and
  control primitives (`CreateStack`, `CreateGrid`, `CreateBorder`, `CreateLabel`, `CreateButton`,
  `CreateTextInput`, `CreateCheckbox`, `ApplyLayout`, `SetVisible`) mapped to CSS Flexbox/Grid on the web
  (`DomWidgetRenderer`) and native controls on Avalonia (`AvaloniaWidgetRenderer`) without DOM leakage.
- **Composable platform escape hatches.** Web exposes `HtmlElement` / `Html.Element<TElement>` and
  fluent extensions (`.Html(...)`, `.HtmlInput(...)`, `.Class(...)`, `.BindClass(...)`, `.Attr(...)`,
  `.BindAttr(...)`, `.Style(...)`, `.BindStyle(...)`, `.On(...)`); Avalonia exposes `.Control(...)` and
  `.Classes(...)` through the same `ElementWidget.AddMountHook` mechanism.

## What was built

| Piece | Where | State |
|---|---|---|
| Reactive core: `Signal`, `Computed`, covariant `IReadable<out T>`, effects with compute/apply phases, ownership and cleanup, error boundaries, batching, keyed `Map` | `src/Metanui.Reactive`, spec `docs/design/0001-reactive-core.md` | complete, tested on .NET and Bun |
| Platform-neutral widget builders: `Widget`, `ElementWidget`, `Component`, `VStack`, `HStack`, `Grid`, `Border`, `Label`, `Button`, `TextInput`, `Checkbox`, `Flow` (`Show`, `For`, `Group`, `Empty`), `WidgetModifiers`, `IWidgetRenderer`, `WidgetApp` | `src/Metanui.Ui`, `src/Metanui.Ui.Scenarios` | active (v2), tested on .NET and Bun |
| Web DOM renderer & escape hatches: `DomWidgetRenderer`, `HtmlElement`, `Html`, `WebWidgetExtensions`, `MicrotaskScheduler`, `WebApp.Mount` | `src/Metanui.Ui.Web`, `tests/js/ui-web` | active (v2), tested on Bun (`fake-dom`) |
| Avalonia renderer & headless suite (`Avalonia 12.2.2`): `AvaloniaWidgetRenderer`, `AvaloniaDispatcherScheduler`, `AvaloniaApp.Mount`, `.Control(...)`, `.Classes(...)` | `src/Metanui.Ui.Avalonia`, `tests/Metanui.Ui.Avalonia.Tests` | implemented, tested on Avalonia Headless |
| Counter sample app & browser host | `samples/Metanui.Samples.Counter`, `samples/counter-web` | migrated to v2, smoke-tested & bundled |
| Historical spikes & design archive | `spikes/BUILDERS-SPIKE.md`, `spikes/Metanui.Spike.Counter`, `docs/handoff.md` | kept for reference (`Metanui.Ui.Generators` retired) |

A component written with `Metanui.Ui` v2 (`samples/Metanui.Samples.Counter/CounterList.cs`):

```csharp
protected override Widget Build() =>
    new VStack(spacing: 8)
        .Class("counter-list")
        .Html(el => el.SetAttribute("data-testid", "counter-list"))
        .Children(
            new Label("Counters").FontSize(20).Bold(),
            new HStack(spacing: 6)
                .AlignCenter()
                .Children(
                    new Checkbox("Show summary").BindChecked(_showSummary),
                    new Label("Show summary")
                ),
            new Grid(rows: "Auto, Auto", columns: "Auto, *", spacing: 8)
                .BindVisible(_showSummary)
                .Html(el => el.SetAttribute("data-testid", "summary-grid"))
                .Children(
                    new Label("Summary:").Bold().Row(0).Column(0),
                    new Label().BindText(_count, n => $"In list: {n}").Row(0).Column(1),
                    new Label("State:").Row(1).Column(0),
                    new Label("Keyed items").Row(1).Column(1)
                ),
            new Button("Add counter").OnClick(AddCounter),
            Show(
                () => _entries.Value.Count == 0,
                then: () => new Label("No counters yet"),
                otherwise: () => new Label("Counters keep their own state")
            ),
            For(
                _entries,
                key: entry => entry.Id,
                item: entry =>
                    new Counter($"#{entry.Id}").OnRemove(() => RemoveCounter(entry.Id))
            )
        );
```

## Results (Metano 5.1.1)

- **Tests:**
  - `.NET` (`dotnet test`): **211** passing (`Metanui.Reactive.Tests` `148`, `Metanui.Ui.Tests` `44`, `Metanui.Ui.Avalonia.Tests` `19` including 11 `RendererContractScenarios`, layout/scheduler checks, and an interactive headless `PortableCounterBoard`).
  - `Bun` (`bun test`): **239** passing (`808` assertions across `12` files), including cross-platform scenarios, DOM `IWidgetRenderer` contract tests, Web escape hatches, tree-shaking verification, and counter smoke tests.
- **UI & DOM optimizations (`bench/ui-mount/` vs pre-optimization spike baseline in `spikes/BUILDERS-SPIKE.md`):**
  - Promoting builders to v2 replaced `span.TextContent` reassignment with in-place DOM `Text` node (`firstChild.Data`) updates, replaced `int?`/`bool?` with sentinel/enum checks (eliminating all `InvalidOperationException` throws from `DomWidgetRenderer` and `element-widget.ts`), removed `List<Action<object>>` mount hooks via closure chaining, and allocated `ElementStyle` lazily.
  - **Host macOS arm64 (Node `v24.11.0` V8 / Bun `1.4.2` JSC):**
    - Node V8: `mount 1,000 rows` **-12.6%** (`11.41 ms` vs `13.06 ms`), `mount 10,000 rows` **-7.4%** (`209.76 ms` vs `226.63 ms`), `update every 10th` **-18.6%** (`0.56 ms` vs `0.69 ms`), `update single row x1,000` **-33.6%** (`1.46 ms` vs `2.20 ms`), 10k retained heap **350,883.2 KB** (`35,930 B/row`, **-0.1%**).
    - Bun JSC: `update every 10th` **-24.1%** (`0.15 ms` vs `0.20 ms`), `update single row x1,000` **-33.2%** (`0.21 ms` vs `0.31 ms`), `append 1,000 rows` **-17.1%** (`6.32 ms` vs `7.62 ms`), 10k retained heap **139,816.0 KB** (`14,317 B/row`, **-0.3%**).
  - **Linux arm64 Docker Sandbox (`sbx`, 10 vCPU, idle `load 0.00..1.09`, Bun `1.4.5` / Node `v22.24.0`):**
    - Bun `1.4.5` JSC: `mount 10,000 rows` `59.54 ms`, `update single row x1,000` `0.21 ms` (`-33.4%` vs spike), `append 1,000 rows` `5.16 ms` (`-32.3%`), 10k retained heap `139,821.8 KB` (`14,318 B/row`, `-0.3%`).
    - Node `v22.24.0` V8: `update single row x1,000` `1.15 ms` (`-47.9%` vs spike), 1k heap `35,064.1 KB` (`35,906 B/row`, `-0.3%`), 10k heap `350,762.5 KB` (`35,918 B/row`, `-0.1%`). (Chromium/Playwright was unavailable in the minimal sandbox image.)
- **Bundles (`bench/ui-mount/bench-bundle.ts`, `Bun.build` + `zlib`):**
  - **Counter sample (`samples/counter-web/main.ts`):** `89,085 B` minified, `21,868 B` gzip, `19,439 B` brotli (`115` modules; `173,219 B` unminified).
  - **Minimal tree-shaken (`tests/js/ui-web/tree-shaking/minimal-builders.ts`, `VStack` + `Label` + `Button`):** `72,692 B` minified (`-775 B` vs spike minimal), `18,649 B` gzip, `16,669 B` brotli (`90` modules); `ShowWidget`, `ForWidget`, `ListRegion`, `GroupWidget`, `Grid`, `Border`, `Checkbox`, `TextInput`, `WidgetModifiers`, `HtmlElement`, and `WebWidgetExtensions` are tree-shaken out.
- **Real-browser DOM benchmark (`bench/browser-dom/`, Chromium `160.0.8195.19` on Apple M1 Pro):**
  - Comparing compiled **Vanilla DOM**, **compiled SolidJS (`1.9.7` via `babel-preset-solid`)**, and **`Metanui.Ui` v2** across the 9 keyed `js-framework-benchmark` workloads (full click → paint frame latency, 7 rounds / 5 for 10k):
    - **Memory & large/batch workloads:** After 10,000 rows, Metanui uses **13.03 MB** post-GC JS heap (**-8.0%** vs SolidJS `14.17 MB`), runs `append 1,000 rows` in **18.90 ms** (**-42.2%** vs SolidJS `32.70 ms`), `replace 1,000 rows` in **20.90 ms** (**-32.8%** vs SolidJS `31.10 ms`), `create 10,000 rows` in **169.80 ms** (**+14.3%** vs SolidJS, **+6.4%** vs Vanilla), and `update every 10th` in **4.70 ms** (**+9.3%** vs SolidJS `4.30 ms`).
    - **Identified optimization targets:** `swap 2 rows (1 <-> 998)` (`14.50 ms` vs SolidJS `2.20 ms` — lacks LIS/small-move fast path in `ListRegion.Arrange`) and `select row` (`2.60 ms` vs SolidJS `1.10 ms` — O(N) `_selected.Value == row.Id` binding vs `createSelector`).
    - **Benchmark app bundle:** `80,416 B` min / `20,647 B` gzip (`18,453 B` brotli) vs SolidJS `19,761 B` min / `7,784 B` gzip.
- **Reactive core performance (`scripts/bench-reactivity.sh`, `bench/reactivity/README.md`):**
  - Harness tests: **12/12 pass**.
  - On Linux arm64 Docker Sandbox (`sbx`, `load 0.18..1.09`): **Bun 1.4.5 (JSC)** beats Solid 2.0 across all 20 benchmarks (e.g., `updateSignals` `437.78 ms` vs `1,513.34 ms`, `2-10x5 - lazy80%` `207.50 ms` vs `1,786.31 ms`) and beats alien-signals on 15/20 benchmarks; **Node v22.24.0 (V8)** beats Solid 2.0 on 17/20 benchmarks (`cellx1000`, `cellx2500`, and Node v22 `createSignals` remain open; on host Node `v24.11.0`, `createSignals` is `1.74 ms`, `-84%` vs Solid 2.0).

## Where to look

- `docs/handoff.md`: current engineering status, Metano tracking, and next steps.
- `spikes/BUILDERS-SPIKE.md`: spike validation notes and pre-optimization baseline vs legacy DSL v1.
- `docs/design/`: reactive core spec and TypeScript audit (`0001`), prior DSL v1 record (`0002`), and fluent nodes record (`0003`).
- `plans/`: work plans with phase summaries and recaps.

## Build and benchmarks

```sh
dotnet tool restore
dotnet build                                         # also transpiles to targets/js/* through Metano
dotnet test
bun install
bun test
bun run --cwd samples/counter-web build              # builds samples/counter-web/dist/main.js
bun run --cwd bench/ui-mount bench:bun               # UI benchmark on Bun (JSC)
bun run --cwd bench/ui-mount bench:node              # UI benchmark on Node (V8)
bun run --cwd bench/ui-mount bench:bundle            # bundle size & tree-shaking breakdown
bun run --cwd bench/browser-dom test                 # verify real Chromium DOM benchmark apps
bun run --cwd bench/browser-dom bench                # Chromium DOM benchmark vs SolidJS & Vanilla
```
