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
- **The IDE runs both generators** (confirmed in Rider): Blazor's `Counter : ComponentBase` and ours collided
  (duplicate `@code` members, ambiguous references, and `Counter.Create` unresolved in `CounterApp.cs`).
  Fix, verified in Rider (0 errors in both `.razor` files and `CounterApp.cs`):
  - each `.razor` declares `@inherits Metanui.Ui.Razor.RazorComponent<T>`;
  - in the IDE, Blazor's generator owns the class, and ours emits only `RazorComponent<T>`: a
    `Component<T>` that also satisfies Razor (`IComponent`, `BuildRenderTree`), so C# around the component
    sees `Create`;
  - in a real build (command line and Metano's workspace), a target drops Blazor's generator and adds a
    marker to `AdditionalFiles`; with the marker, our generator emits the whole component with base
    `Component<T>`.
  - The mode is decided per invocation. Detecting it with `DesignTimeBuild` through the generated
    `.editorconfig` failed: Rider's design-time build rewrites that shared file, and Metano's
    `MSBuildWorkspace` is itself a design-time build.
  - The IDE condition is `BuildingByReSharper` (Rider) or `BuildingInsideVisualStudio` (VS). VS Code was
    not checked.
  - Blazor's analyzer BL0005 (a parameter set outside its component) fires in the IDE; it is silenced in the
    sample's `.editorconfig`. Rider also reports `AddCounter` as unused (an `@onclick` on a plain element is
    not linked to the method).
- **One shared base, no self-reference.** `_Imports.razor` declares `@inherits Metanui.Ui.Razor.RazorComponent`
  once, a non-generic design-time base: `IComponent`, `BuildRenderTree`, `Content`; it also hides
  `ComponentBase`'s lifecycle. At design time the generator also emits, per component, a partial with the typed
  `Create` overloads, so C# around a `.razor` component type-checks. `_Imports.razor` usings apply to every
  component; `Microsoft.AspNetCore.*` usings are dropped from the generated code.
- **Events need no new syntax.** `@onclick="Handler"` is Blazor's typed event attribute once
  `@using Microsoft.AspNetCore.Components.Web` is imported. Without that using, Razor drops the attribute,
  which is why Rider saw `AddCounter` as unused. With it, the editor completes event names, checks the handler
  type and links the method. `onclick="@Handler"` (a plain attribute with a delegate value) also works, and the
  generator accepts both. A custom form such as `on:click="@Handler"` compiles in the editor as a plain
  attribute, but gets no event completion or handler typing.
- Rider (via its MCP lint): 0 errors and 0 warnings on `Counter.razor`, `CounterList.razor`, `_Imports.razor`
  and `CounterApp.cs`, only allocation hints. Build clean; smoke 5/5; .NET 247, Bun 222.
