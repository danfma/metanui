# Fluent render nodes

Make the fluent form the primary way to write elements in `Render`. A node is configured with chained
modifiers (`Button().TextContent("Add").OnClick(Add)`), children go in a `using` block, and `if`/`foreach`
stay statements. Two source generators make it work: a node-surface generator emits the render-only fluent
API from the platform's element types, and the render generator rewrites chains into the existing
builder-lambda `Build`. Nothing new runs at run time or reaches Metano. Spec:
`docs/design/0003-fluent-render-nodes.md`.

## For Future Agents
As work proceeds: mark checkboxes `- [x]` as items complete; when a phase is done, set its status to
`Complete` and write its **Phase Summary** (what was done, key decisions, anything needed to continue with
zero context); run the phase's **Verification Plan** and record the result before moving on. When all phases
are done, fill in **Final Recap** and **Deployment Plan**.

Context:
- **Decisions (maintainer, 2026-11-30; details in 0003 "Status"):**
  - modifiers exist only in `Render`;
  - attributes are declared with `[HtmlAttribute]`, plus `.Attr` and `.Data`;
  - for a boolean attribute, `true` adds it and `false` removes it;
  - styles use only the open `.Style(name, value)`;
  - events keep their extension's signature;
  - the builder lambda stays as the escape hatch.
- **Reference code:** branch `spike/fluent-nodes` (109d17b; `NodeSurfaceGenerator.cs`, the chain/scope
  reading in `RenderReader`, `UsingScopeSpikeTests`), unreviewed. Port it; do not merge the branch. The
  `out var` scope form (`spike/using-scope`) is dropped.
- **Base:** the render generator on `main` (`plans/render-generator.md`): `Metanui.Ui.Generators`
  (Reading → Ir → Emitting, `RuntimeNames`, `MetanuiSymbols`, MUI0001-MUI0014), with its tests in
  `tests/Metanui.Ui.Generators.Tests`.
- **Metano facts:** `[Ignore]` is not inherited (#856); an `[Ignore]`d extension member still turns its
  class into module functions (#858); MSBuild `-p:` properties do not reach Metano's workspace (#857).
  Generators do not see each other's output within one compilation, so the render generator reads the node
  surface as metadata from `Metanui.Ui.Web`.
- **Rules:**
  - Run `scripts/update-metano.sh` first.
  - Before closing a phase, run the reviewers: `compiler-man`, `bob`, `backend-reviewer`,
    `architecture-reviewer`, and `frontend-reviewer` for hand-written TS.
  - Never hand-edit `targets/js/*/src`.
  - Commits end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
  - Branch `feat/fluent-render-nodes`. Fast-forward `main` after each green, reviewed phase.

## Phase 1: Node surface and chain reading
Status: Not started

- [ ] `[RenderNodes]` (`Metanui.Ui`, `[Ignore]`) and `NodeSurfaceGenerator` in `Metanui.Ui.Generators`. For a
  `partial` factory class marked `[RenderNodes]`, it emits:
  - one no-argument `[Ignore, RenderOnly]` node factory per `void F(Action<TElement>)`, which throws
    `RenderOnlyException`;
  - one flat `TElementNode : IDisposable` interface per element type, with property modifiers in four forms
    (`T`, `Signal<T>`, `Computed<T>`, `Func<T>`) and event modifiers from the namespace's extension methods;
  - XML docs copied from the mapped member.
  Equatable incremental pipeline; names in `RuntimeNames`.
- [ ] MUI0015: a `[RenderNodes]` class that is not `partial`.
- [ ] `Html` becomes `partial` and gets `[RenderNodes]`. `Metanui.Ui.Web` references the generator as an
  analyzer. No new member reaches `targets/js/metanui-ui-web` (TS unchanged).
- [ ] Render generator: read a node chain (a factory root plus modifiers) as an element. Each modifier is
  read as follows:
  - a property becomes an assignment, bound when dynamic;
  - a `Signal`/`Computed` argument is bound through `.Value`;
  - a `Func` argument is inlined when expression-bodied and called otherwise;
  - an event becomes a call on the element.
- [ ] Scopes: `using (var x = chain) { ... }`, `using (chain) { ... }`, a chain alone as a leaf, and
  modifier statements on the scope variable inside its block.
- [ ] MUI0017 (a scope variable used other than as a modifier receiver) and MUI0018 (a `using`
  declaration for a node).
- [ ] Tests:
  - the surface generator's output, MUI0015, and incrementality;
  - chain and scope emission, with equivalence to the builder lambda (byte-identical `Build`);
  - each value form;
  - MUI0017 and MUI0018.

### Verification Plan
- `dotnet build` passes with 0 warnings. `dotnet test` and `bun test` are green.
- `git diff main -- targets/js/metanui-ui-web targets/js/metanui-ui` shows no change.

### Phase Summary
_(write when phase completes)_

## Phase 2: Attributes and styles
Status: Not started

- [ ] Runtime: `HTMLElement` gains `SetAttribute`, `RemoveAttribute` and `Style` (`CSSStyleDeclaration` with
  `SetProperty`/`RemoveProperty`) in the hand-written `[External]` interfaces. The fake DOM
  (`tests/js/fake-dom`) supports them.
- [ ] `[HtmlAttribute(name, Name = ..., On = typeof(...), Type = ...)]` (`Metanui.Ui.Web`, `[Ignore]`,
  repeatable) on the factory class. Each declaration becomes a modifier in four forms on every node, or on
  the `On` nodes only:
  - a string attribute: `null` removes it;
  - a `bool` attribute: `true` adds it with an empty value, `false` removes it.
- [ ] Open forms on every node: `.Attr(name, value)`, `.Data(name, value)` (`data-` prefix) and
  `.Style(name, value)`, in four forms each.
- [ ] Render generator rewrites:
  - attribute modifiers become `SetAttribute`/`RemoveAttribute`;
  - style modifiers become `Style.SetProperty`/`RemoveProperty`;
  - each is bound when dynamic.
- [ ] Declare a first set on `Html`: `id`, `title`, `role`, `aria-label`, `hidden` (bool), `href` (on an
  anchor element, if one is added; otherwise left for later).
- [ ] Tests:
  - generator emission for each form, including the `null` and `bool` cases;
  - a Bun test on the fake DOM showing attributes and styles set, updated and removed through bindings.

### Verification Plan
- The generator tests and the new Bun test are green; .NET and Bun suites are green.

### Phase Summary
_(write when phase completes)_

## Phase 3: Component children
Status: Not started

- [ ] The component stub the render generator emits returns a node (`IDisposable`) instead of `void`.
- [ ] `using (Component(args)) { ... }` sets `Content = () => { block read as a render body }`.
- [ ] MUI0016: a component given a children block has no settable `Content`.
- [ ] Tests:
  - emission: children with an `if` and a `foreach` inside;
  - MUI0016;
  - a .NET and Bun scenario where the children's bindings and `For`/`Show` regions live under the
    component's owner and are disposed with it.

### Verification Plan
- The generator tests and the new scenario are green on .NET and Bun.

### Phase Summary
_(write when phase completes)_

## Phase 4: Migration
Status: Not started

- [ ] Move `Counter` and `CounterList` to the fluent form, with a component used with children if the
  sample has a natural place for one.
- [ ] Docs:
  - in 0002 "Render generator (v2)", fluent becomes the primary form and the lambda the escape hatch, and
    the known limit "children of a called component" is closed;
  - 0003 gets a "Delivered" note;
  - the handoff is updated.
- [ ] Measure the sample bundle against `main` (expected identical) and record it.
- [ ] Rerun what the render generator left unverified: strict `tsc` on the generated packages, the bench
  (`bench/ui-mount`, if still present, and `bench/reactivity`), and a Chrome check of the sample.

### Verification Plan
- `dotnet build`, `dotnet test` and `bun test` are green. The bundle is recorded. Strict `tsc`, the bench
  and the Chrome results are recorded.

### Phase Summary
_(write when phase completes)_

## Final Recap
_(write when all phases complete)_

## Deployment Plan
_(write when all phases complete)_
