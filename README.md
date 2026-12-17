# Metanui

A UI toolkit experiment in C# 15 / .NET 11: a fine-grained reactive core (signals, computeds, effects,
ownership; SolidJS-style, no virtual DOM) paired with UI builders and renderers. On .NET they run natively;
for the web they are transpiled to TypeScript by [Metano](https://github.com/danfma/metano).

**Status: active exploration — widget builders spike (2026-12-17, Metano 5.1.1).** Earlier work on an
HTML-centric `Render()` DSL + Roslyn source generators was archived on 2026-12-01 (`docs/handoff.md`) after
hitting C# markup limits and DOM leakage in `INodePort`. The new spike (`spikes/Metanui.Spike.Builders`)
validates MewUI/Flutter-like deferred widget builders with `Flow` control-flow functions and Web HTML escape
hatches, eliminating Roslyn source generators from UI authoring.

## Why the direction shifted

- **Typed UI blocks instead of HTML-in-C# markup.** Writing `Div`/`Section`/`ClassName` in C# pushed the
  earlier DSL toward two Roslyn source generators (`Metanui.Ui.Generators`), 19 diagnostics, and `[Ignore]` /
  `using` boilerplate. Typed builders (`new VStack(spacing: 8).Padding(16).Children(...)`) combined with
  static `Flow` functions (`Show`, `For`, `Empty`) read cleanly in plain C# 15 with full IDE completion and
  zero code generation.
- **A genuinely platform-neutral renderer port.** `INodePort` leaked DOM semantics (loose text nodes,
  invisible comment anchors, arbitrary child containers). `IWidgetRenderer` exposes high-level layout and
  control primitives (`CreateStack`, `CreateGrid`, `CreateBorder`, `CreateLabel`, `CreateButton`,
  `CreateTextInput`, `CreateCheckbox`, `ApplyLayout`, `SetVisible`) that map to CSS Flexbox/Grid on the web
  and native controls on desktop targets (such as Avalonia later).
- **Composable Web escape hatches.** Anything outside the shared widget set stays accessible through
  `HtmlElement` / `Html.Element<TElement>` and Web-only fluent extensions (`.Html(...)`, `.HtmlInput(...)`,
  `.Class(...)`, `.Attr(...)`, `.Style(...)`, `.On(...)`) without leaking DOM types into `Core`.

## What was built

| Piece | Where | State |
|---|---|---|
| Reactive core: `Signal`, `Computed`, covariant `IReadable<out T>`, effects with compute/apply phases, ownership and cleanup, error boundaries, batching, keyed `Map` | `src/Metanui.Reactive`, spec `docs/design/0001-reactive-core.md` | complete, tested on .NET and Bun |
| Widget builders spike: deferred mount-once widgets (`VStack`, `HStack`, `Grid`, `Border`, `Label`, `Button`, `TextInput`, `Checkbox`), `Flow` (`Show`, `For`, `Empty`), `IWidgetRenderer`, `DomWidgetRenderer`, HTML escape hatches | `spikes/Metanui.Spike.Builders`, `spikes/builders-web`, report `spikes/BUILDERS-SPIKE.md` | validated on fake DOM and benchmarked |
| DSL v1 & Render generator (prior baseline): `INodePort`, `Bind`/`Live`/`Text`, `For`/`Show`, `Component<TSelf>`, `Render()` -> `Build()` source generator, fluent nodes (phase 1) | `src/Metanui.Ui`, `src/Metanui.Ui.Web`, `src/Metanui.Ui.Generators`, `samples/` | complete baseline for comparison |

A component written with the widget builders (`spikes/Metanui.Spike.Builders/Sample/CounterList.cs`):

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

- **Reactive core performance** (`scripts/bench-reactivity.sh`, `bench/reactivity/README.md`):
  - On Apple Silicon under interactive load (`load 6.54..7.56`, single run with Metano 5.1.1 + `IReadable<out T>`):
    - **Bun 1.4.2 (JSC):** 24–86% faster than Solid 2.0 across all 20 benchmarks, and faster than or within +4% of alien-signals.
    - **Node v24.11.0 (V8):** `createSignals` improved to 1.74 ms (-84% vs Solid 2.0, -75% vs alien-signals), faster than Solid 2.0 on 18 of 20 benchmarks (still slower on `cellx1000` and `cellx2500`).
  - Idle-host Linux baseline numbers (Metano 3.1.0) remain in `bench/reactivity/README.md`.
- **Builders vs DSL v1** (`spikes/builders-web/bench.ts`, `spikes/BUILDERS-SPIKE.md`):
  - **Mount 10k rows:** 57.77 ms vs 53.05 ms on Bun/JSC (+8.9%), 226.63 ms vs 221.14 ms on Node/V8 (+2.5%).
  - **Retained heap (post-GC, 10k rows):** 140.3 MB vs 137.3 MB on JSC (+2.2%), 351.2 MB vs 350.6 MB on V8 (+0.2%), confirming transient `Widget` descriptors are reclaimed after mount.
  - **Code footprint:** 1,587 non-blank/non-comment C# LOC across 43 files (`Core` + `Web`) vs 2,840 LOC across 65 files for `Metanui.Ui` + `Metanui.Ui.Web` + `Metanui.Ui.Generators` (-44.1%).
- **Bundles** (`bun build --target=browser --conditions=bun --minify`, Metano 5.1.1):
  - **Full sample (`spikes/builders-web/main.ts`):** 87,835 B minified, 21,499 B gzip (`zlib`), 19,106 B brotli (111 modules), vs `samples/counter-web/main.ts`: 79,004 B minified, 20,798 B gzip, 18,703 B brotli (108 modules).
  - **Minimal tree-shaken (`spikes/builders-web/minimal.ts`, `VStack` + `Label` + `Button`):** 73,467 B minified, 18,639 B gzip, 16,629 B brotli — 1,266 B gzip (-6.4%) smaller than DSL v1 minimal (`tests/js/ui-web/tree-shaking/div-and-click.ts`, 19,905 B gzip).
- **Tests:** 248 on .NET (148 reactive, 39 UI, 61 generator) and 232 on Bun (including 7 builders smoke tests and 2 `fake-dom` tests).

## Where to look

- `spikes/BUILDERS-SPIKE.md`: architecture notes, Metano 5.1.1 TypeScript audit, and full benchmark tables.
- `docs/handoff.md`: prior DSL v1 / generator state, Metano issue tracking, and core open items.
- `docs/design/`: reactive core spec and TypeScript audit (0001), DSL v1 and render generator record (0002), and fluent nodes spec (0003).
- `plans/`: work plans with phase summaries and recaps.

## Build and benchmarks

```sh
dotnet tool restore
dotnet build                                         # also transpiles to targets/js/* through Metano
dotnet test
bun install
bun test
bun --expose-gc spikes/builders-web/bench.ts         # UI benchmark: Builders vs DSL v1
bun spikes/builders-web/bench-bundle.ts              # bundle size & tree-shaking breakdown
```
