# Razor as a front-end of the render generator (probe, 2026-12-01)

The question: can a Metanui component be written in Razor (`.razor`) with full editor support, while the build
compiles it into a Metanui `Build` through our own generator instead of Blazor's?

## Findings

1. **Razor's compiler rejects a C# Metanui component used as a tag.** It is the same compiler the editor uses.
   - `<Counter Label=... />` with `Counter : Component<Counter>` reports RZ10012: Razor only knows types that
     implement Blazor's `IComponent`.
   - The C# Razor generates derives from `ComponentBase` and needs `Microsoft.AspNetCore.Components`.
2. **A component written in `.razor` is understood, with no false error.** `EditorView` references
   `Microsoft.AspNetCore.App` for the editor only. `Badge.razor` declares `[Parameter]` properties, one of them a
   `Signal<int>`, and `Probe.razor` uses it from a `foreach` over `Entries.Value`. The only error is the
   deliberate `<Bogus>` tag (RZ10012). Rider and VS Code were not opened; the Razor compiler result is the proxy.
3. **The build can drop Blazor's generator and keep the files for ours.**
   - Removing the Razor analyzer before `CoreCompile` builds cleanly.
   - The `.razor` files still reach the compiler as `AdditionalFiles`, so a generator receives them.
   - `SuppressRazorSourceGenerator=true` had no effect on SDK 11.0.100.
4. **Metano passes `AdditionalFiles` to generators.** A throwaway generator listing them, run in the counter
   sample, came out in the transpiled TypeScript (`AdditionalFilesSeen.names = "Probe.razor"`).

## What it would take

- **A Razor front-end for the existing IR.** It would parse the `.razor` markup, the `@if`/`@foreach`, the
  expressions and the `@code` members, and emit the `Build` partial. The `@code` members would be copied with
  `[Parameter]` stripped. Two parser options: the Razor language parser (packaging a compiler dependency inside
  an analyzer), or a parser of our own for the subset.
- **Two pipelines.** The editor sees a Blazor component; the build sees a Metanui component.
- **Diagnostics for every Blazor feature the editor accepts and Metanui does not:** `@bind`, `EventCallback`,
  lifecycle methods, `RenderFragment` child content. A user would otherwise expect Blazor behavior
  (re-render) from code that runs once.
- **The ASP.NET framework reference stays in the project for the editor only.** It must not reach the
  transpiled code.
