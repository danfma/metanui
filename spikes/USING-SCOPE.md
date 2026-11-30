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
