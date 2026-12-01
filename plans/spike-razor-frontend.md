# Spike: Razor as a front-end of the render generator

Goal: write a Metanui component in `.razor` with the stock Razor editor (Rider/VS Code see a Blazor
component) and compile it, through our generator, into a Metanui component that Metano transpiles. Branch
`spike/razor-frontend`; throwaway code; findings to the README of `spikes/razor-frontend`.

## For Future Agents
Mark checkboxes as items complete; set a phase `Complete` with its summary; run its verification first.

Context: editor check done 2026-12-01 (maintainer, Rider: highlighting, completion, go-to-definition, rename and
type errors all work on `spikes/razor-frontend/EditorView`). Facts: the Razor generator can be dropped from the
build (remove its analyzer before `CoreCompile`); `.razor` files reach generators as `AdditionalFiles`, also in
Metano's workspace.

## Phase 1: Metano without Blazor's generator
Status: Complete
- [x] A Razor-SDK project with `FrameworkReference Microsoft.AspNetCore.App`, Metano and the drop target:
  `dotnet build` and Metano both succeed, and no Blazor class reaches `targets/js`.

## Phase 2: Razor → Render translation
Status: Complete (subset)
- [x] Generator `RazorComponentGenerator`: parse the subset (`@using`, elements, `class`, `@onclick`, text,
  `@expr`/`@(expr)`, `@if`/`else`, `@foreach`, PascalCase component tags with attributes, `@code`) into a C#
  `Render` body (builder lambdas), read it with the existing `RenderReader` in an in-memory compilation that
  holds the class skeleton (`@code` members, `[Parameter]` stripped), and emit the class plus `Build`.
- [ ] Unsupported Razor (other directives, `@bind`, attributes without a mapping): a diagnostic.

## Phase 3: End to end
Status: In progress
- [x] `CounterList` (and `Counter`) of the sample as `CounterList.razor`; the counter smoke test (Bun) passes unchanged.
- [ ] Record the findings and a recommendation.

## Findings so far (2026-12-01)
- `Counter.razor` and `CounterList.razor` compile through `RazorComponentGenerator` into Metanui components;
  Metano transpiles them; the counter smoke test passes unchanged (5/5); bundle 77,913 B / 20,496 B gzip
  (main: 77,903 / 20,499). .NET 247, Bun 222.
- Bug found and fixed: pass 2 must replace the pass-1 class tree, or the `@code` members are duplicated and
  bind to nothing (KeyedBy was then copied as written).
- **Open: the IDE runs both generators.** With Blazor's generator active (as in a design-time compilation),
  Blazor's `Counter : ComponentBase` and ours `Counter : Component<Counter>` collide (CS0263, CS0102, CS0111).
  The build is clean only because it drops Blazor's generator. To check in Rider, then design a fix.
