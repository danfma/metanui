# Metanui

A UI toolkit experiment in C# 15 / .NET 11: a fine-grained reactive core (signals, computeds, effects,
ownership; SolidJS-style, no virtual DOM) and a C# DSL. On .NET they run natively; for the web they are
transpiled to TypeScript by [Metano](https://github.com/danfma/metano).

**Status: archived as an evaluation (2026-12-01).** Metanui was a proving ground for Metano, and it did
that job. It is not continued as a product. This page records what was built, what was measured, and
why it stops here.

## Why it stops

- **The C# DSL has a ceiling below JSX and TSRX.** C# has no markup syntax. The render generator (below)
  gets close, with automatic tracking, `if`/`foreach` as statements, and components called as functions.
  Going further needs a language of our own, and its editor support (a projection language server for
  embedded C#) is months of work.
- **There is no clear user.** Web developers are unlikely to move to a C# UI stack. Competing with Blazor
  is possible (its WASM payload is large), but it is not the goal of a proving ground.
- **The platform port leans toward the DOM.** Text as a child node, anchors as invisible siblings, and
  any element able to hold children fit the DOM. Avalonia would need adapters for each of these.
  Multi-platform support was never validated: no Avalonia adapter was written.
- **The bigger problem is the gap between C# logic and a TypeScript UI.** Today that gap is bridged with
  DTOs and API contracts. A mixed C# + TSX project would need a unified build (csproj and Bun) and seamless
  consumption of the generated API. Whether that is worth it is an open question, outside this repository.

## What was built

| Piece | Where | State |
|---|---|---|
| Reactive core: `Signal`, `Computed`, effects with compute/apply phases, ownership and cleanup, error boundaries, batching, a keyed `Map` | `src/Metanui.Reactive`, spec `docs/design/0001-reactive-core.md` | complete, tested on .NET and Bun |
| UI layer: platform-neutral port, `Bind`/`Live`/`Text`, keyed `For`, `Show`, components (`Component<TSelf>`, `Prop<T>`) | `src/Metanui.Ui`, design `docs/design/0002-dsl-binding.md` | complete |
| Web adapter: hand-written `[External]` DOM subset, `Html` factories, events, microtask scheduler | `src/Metanui.Ui.Web` | complete for the sample |
| Render generator: a declarative `Render()` compiled into `Build()` (option D), with 14 diagnostics and an analyzer | `src/Metanui.Ui.Generators`, `plans/render-generator.md` | complete |
| Fluent node surface: `Button().TextContent("x").OnClick(Add)`, `using (Section()) { ... }` | `src/Metanui.Ui.Generators/Surface`, spec `docs/design/0003-fluent-render-nodes.md` | phase 1 of 4 on `main` |
| Sample: `Counter`, `CounterList` written as `Render`, rendered by `samples/counter-web` | `samples/` | smoke-tested on a fake DOM; the hand-written v1 was checked in Chrome |

A component, as written in the sample:

```csharp
[Ignore] // Metano #856: until Ignore is inherited from Component.Render.
protected override void Render()
{
    Section(section =>
    {
        section.ClassName = "counter-list";
        P($"In list: {_entries.Value.Count}");            // bound: it reads a signal

        if (_entries.Value.Count == 0)                    // becomes Show
        {
            Span("No counters yet");
        }

        foreach (var entry in _entries.Value.KeyedBy(entry => entry.Id))   // becomes a keyed For
        {
            Counter(label: $"#{entry.Id}", onRemove: () => RemoveCounter(entry.Id));
        }
    });
}
```

## Results

- **Reactive core performance** (js-reactivity-benchmark, `bench/reactivity/README.md`):
  - on Bun (JavaScriptCore), 25–89% faster than Solid 2.0, and between 29% faster and 15% slower than
    alien-signals;
  - on V8, faster than Solid 2.0 except `createSignals` and `cellx1000`, and well behind alien-signals
    (1.6–4.9×).
- **Bundle:** the counter sample is about 78 KB minified, 20.5 KB gzip, for the core, the UI layer and
  the web adapter.
- **Generated code costs nothing at run time.** The render generator and the fluent surface emit the same
  `Build` as hand-written code, and the fluent spike measured a byte-identical bundle.
- **Tests:** 246 on .NET (61 of them generator tests) and 222 on Bun, sharing scenarios across both.

## What it gave Metano

About thirty issues reported upstream from real code. Many were fixed along the way (4.0.1 to 4.1.0):
- initializers lowered without IIFEs;
- self-typed CRTP statics (`new this()`);
- spread `params`;
- custom interpolated string handlers;
- strict-mode fixes.

The issues still open are listed in `docs/handoff.md`. Each workaround in the code is marked
`// Metano #<n>`.

## Where to look

- `docs/handoff.md`: the state, the open issues and what would come next.
- `docs/design/`: the reactive core spec and its TypeScript audit (0001), the DSL and render generator
  record (0002), and the fluent nodes spec (0003).
- `plans/`: each piece of work with its phase summaries and recap.
- Branches that were not merged:
  - `feat/fluent-render-nodes`: phase 2 started; `IReadable<out T>` covariant read interface, not
    reviewed;
  - `spike/render-generator`, `spike/using-scope`, `spike/fluent-nodes`, `spike/dsl-shapes`: the spikes
    behind the designs.

## Build

```sh
dotnet tool restore
dotnet build      # also transpiles to targets/js/* through Metano
dotnet test
bun install
bun test
```
