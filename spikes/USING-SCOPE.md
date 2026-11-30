# Spike: `using` scopes as an element form in Render (2026-11-30)

Question (inspired by PanGui's scoped node building): can `Render` write elements as
`using (Div(out var row)) { ... }` instead of the builder lambda `Div(row => { ... })`, and what does it
cost? Branch `spike/using-scope`, throwaway.

- `Html` gets render-only scope overloads (`Div(out HTMLElement)`, `Div()`, `Section(out ...)`,
  `Button(out ...)`), `[Ignore, RenderOnly]`, returning `IDisposable` and throwing if run.
- The generator classifies such a call as `ScopedElement` and reads `using (X(out var e)) { body }` as the
  element `X(e => { body })`; without `out`, the builder parameter gets a fresh name (`__scopeN`).
- Result: the sample (`Counter`, `CounterList`) rewritten with scopes generates byte-identical `.g.cs`
  and TypeScript to the lambda form; smoke test green. Generator tests assert the same equivalence, the
  fresh names, and MUI0007 for a scope outside Render. No run-time or bundle cost: the `using` never
  reaches .NET execution or Metano.
- Readability: same line count (Counter 35/35, CounterList 31/31). The scope form drops the `=>` and the
  `});` closers and reads like nested blocks; the price is `out var` per element that needs a reference,
  one more stub overload per factory, and two ways to write the same element.

## Follow-up: fluent nodes, the hybrid form (branch `spike/fluent-nodes`)

The maintainer preferred `var` over `out` and asked for fluent configuration with source-generated
signal-aware helpers. Result, `CounterList`:

```csharp
using (Section().ClassName("counter-list"))
{
    H2("Counters");
    P($"In list: {_entries.Value.Count}");
    Button().TextContent("Add counter").OnClick(AddCounter);

    if (_entries.Value.Count == 0) { Span("No counters yet"); } else { Span("Counters keep their own state"); }

    foreach (var entry in _entries.Value.KeyedBy(entry => entry.Id))
    {
        Counter(label: $"#{entry.Id}", onRemove: () => RemoveCounter(entry.Id));
    }
}
```

- `[RenderNodes]` (Metanui.Ui) on `Html` makes a second generator (`NodeSurfaceGenerator`) emit, for
  `Render` only and all `[Ignore]`: a no-argument factory per builder factory (`Section()`), and per element
  type a node interface (`HTMLElementNode : IDisposable`) with one method per settable property in four
  forms (value, `Signal<T>`, `Computed<T>`, `Func<T>`) and one per event extension (`OnClick`).
- The render generator reads a chain `X().A(a).B(b)` as `X(x => { x.A = a; x.B(b); })`: a property
  modifier is a write (a value is tracked as usual, a signal becomes `signal.Value` and a reader its body,
  both bound), any other modifier is called on the element. `using (var x = chain) { ... }` and
  `using (chain) { ... }` add children; a bare chain statement is a leaf.
- Generator tests: the fluent form emits the same `Build` as the lambda form; leaves and readers; MUI0007
  for a node factory outside Render. The surface is generated in the platform assembly, so the harness
  runs `NodeSurfaceGenerator` before the render generator (generators do not see each other's output).
- Sample: `Render` lines Counter 35 -> 20, CounterList 31 -> 25. Bundle byte-identical to `main`
  (77,903 / 20,499 B): the nodes and their overloads never reach Metano, and the runtime TS of
  `metanui-ui`/`metanui-ui-web` is unchanged. .NET 226, Bun 222.
- Not needed after all: `Prop<T>` with an implicit conversion from `Signal<T>`. Render-only overloads cost
  nothing in TS (no dispatcher, never emitted), so four overloads per property are free; `Prop<T>` would
  only matter for fluent modifiers usable at run time (hand-written `Build`).
- Open: modifiers exist only for properties the `[External]` DOM interfaces declare (today `TextContent`,
  `ClassName`, `Disabled`, `Value`, `Checked`); attributes, styles and children of components still need
  design; the generated node methods have no XML docs; the `using` form needs a `using` per parent.
