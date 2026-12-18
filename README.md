# Metanui

A UI toolkit experiment in C# 15 / .NET 11: a fine-grained reactive core (signals, computeds, effects,
ownership; SolidJS-style, no virtual DOM) paired with MewUI/Flutter-style deferred widget builders and
platform renderers. On .NET they run natively; for the web they are transpiled to TypeScript by
[Metano](https://github.com/danfma/metano).

**Status: `Metanui.Ui` v2 & `Metanui.Ui.Web` v2 promoted (2026-12-18, Metano 5.1.1).** The deferred
widget builders (`VStack`, `HStack`, `Grid`, `Border`, `Label`, `Button`, `TextInput`, `Checkbox`),
`Flow` control-flow functions (`Show`, `For`, `Group`, `Empty`), `IWidgetRenderer`, and
`DomWidgetRenderer` with Web HTML escape hatches have replaced legacy HTML-DSL v1 (`INodePort` / `View`)
and the retired Roslyn source-generator stack (`Metanui.Ui.Generators`).

## Architecture overview

- **Typed UI blocks instead of HTML-in-C# markup.** Typed widget builders (`new VStack(spacing: 8).Padding(16).Children(...)`)
  paired with static `Flow` functions (`Show`, `For`, `Group`, `Empty`) author cleanly in plain C# 15
  with full IDE completion and zero source generation.
- **A genuinely platform-neutral renderer port.** `IWidgetRenderer` exposes high-level layout and
  control primitives (`CreateStack`, `CreateGrid`, `CreateBorder`, `CreateLabel`, `CreateButton`,
  `CreateTextInput`, `CreateCheckbox`, `ApplyLayout`, `SetVisible`) mapped to CSS Flexbox/Grid on the web
  (`DomWidgetRenderer`) and ready for native desktop adapters (such as Avalonia) without DOM leakage.
- **Composable Web escape hatches.** Anything outside the shared widget set stays accessible through
  `HtmlElement` / `Html.Element<TElement>` and Web-only fluent extensions (`.Html(...)`, `.HtmlInput(...)`,
  `.Class(...)`, `.BindClass(...)`, `.Attr(...)`, `.BindAttr(...)`, `.Style(...)`, `.BindStyle(...)`,
  `.On(...)`) via `ElementWidget.AddMountHook`.

## What was built

| Piece | Where | State |
|---|---|---|
| Reactive core: `Signal`, `Computed`, covariant `IReadable<out T>`, effects with compute/apply phases, ownership and cleanup, error boundaries, batching, keyed `Map` | `src/Metanui.Reactive`, spec `docs/design/0001-reactive-core.md` | complete, tested on .NET and Bun |
| Platform-neutral widget builders: `Widget`, `ElementWidget`, `Component`, `VStack`, `HStack`, `Grid`, `Border`, `Label`, `Button`, `TextInput`, `Checkbox`, `Flow` (`Show`, `For`, `Group`, `Empty`), `WidgetModifiers`, `IWidgetRenderer`, `WidgetApp` | `src/Metanui.Ui`, `src/Metanui.Ui.Scenarios` | active (v2), tested on .NET and Bun |
| Web DOM renderer & escape hatches: `DomWidgetRenderer`, `HtmlElement`, `Html`, `WebWidgetExtensions`, `MicrotaskScheduler`, `WebApp.Mount` | `src/Metanui.Ui.Web`, `tests/js/ui-web` | active (v2), tested on Bun (`fake-dom`) |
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
  - `.NET` (`dotnet test`): **192** passing (`Metanui.Reactive.Tests` `148`, `Metanui.Ui.Tests` `44`).
  - `Bun` (`bun test`): **239** passing (`808` assertions across `12` files), including cross-platform scenarios, DOM `IWidgetRenderer` contract tests, Web escape hatches, tree-shaking verification, and counter smoke tests.
- **UI & DOM optimizations (`bench/ui-mount/` vs pre-optimization spike baseline in `spikes/BUILDERS-SPIKE.md`):**
  - Promoting builders to v2 replaced `span.TextContent` reassignment with in-place DOM `Text` node (`firstChild.Data`) updates, replaced `int?`/`bool?` with sentinel/enum checks (eliminating all `InvalidOperationException` throws from `DomWidgetRenderer` and `element-widget.ts`), removed `List<Action<object>>` mount hooks via closure chaining, and allocated `ElementStyle` lazily.
  - **Node v24.11.0 (V8):** `mount 1,000 rows` improved **-12.6%** (`11.41 ms` vs `13.06 ms`), `mount 10,000 rows` **-7.4%** (`209.76 ms` vs `226.63 ms`), `update every 10th of 1,000` **-18.6%** (`0.56 ms` vs `0.69 ms`), `update single row x1,000` **-33.6%** (`1.46 ms` vs `2.20 ms`), retained heap at 10,000 rows **350,883.2 KB** (`35,930 B/row`, **-0.1%**).
  - **Bun 1.4.2 (JSC):** `update every 10th of 1,000` **-24.1%** (`0.15 ms` vs `0.20 ms`), `update single row x1,000` **-33.2%** (`0.21 ms` vs `0.31 ms`), `append 1,000 rows` **-17.1%** (`6.32 ms` vs `7.62 ms`), retained heap at 10,000 rows **139,816.0 KB** (`14,317 B/row`, **-0.3%**).
- **Bundles (`bench/ui-mount/bench-bundle.ts`, `Bun.build` + `zlib`):**
  - **Counter sample (`samples/counter-web/main.ts`):** `89,085 B` minified, `21,868 B` gzip, `19,439 B` brotli (`115` modules; `173,219 B` unminified).
  - **Minimal tree-shaken (`tests/js/ui-web/tree-shaking/minimal-builders.ts`, `VStack` + `Label` + `Button`):** `72,692 B` minified (`-775 B` vs spike minimal), `18,649 B` gzip, `16,669 B` brotli (`90` modules); `ShowWidget`, `ForWidget`, `ListRegion`, `GroupWidget`, `Grid`, `Border`, `Checkbox`, `TextInput`, `WidgetModifiers`, `HtmlElement`, and `WebWidgetExtensions` are tree-shaken out.
- **Reactive core performance (`scripts/bench-reactivity.sh`, `bench/reactivity/README.md`):**
  - Harness tests: **12/12 pass**.
  - On Apple Silicon with Metano 5.1.1 + `IReadable<out T>`, Bun 1.4.2 (JSC) is 24–86% faster than Solid 2.0 across all 20 benchmarks and faster than or within +4% of alien-signals; Node v24.11.0 (V8) beats Solid 2.0 on 18 of 20 benchmarks (with `cellx1000` and `cellx2500` remaining open).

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
```
