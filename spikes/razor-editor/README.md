# Razor editor check

Question: can Razor be a second front-end of the Metanui render generator, with usable editor support,
without Blazor compiling the files?

Open each project in Rider and in VS Code (C# Dev Kit), open `CounterView.razor`, and note:

1. Syntax highlighting of markup and C# (`@if`, `@foreach`, `@code`).
2. Completion inside C# expressions (`Entries.Value.` should offer `Count`).
3. What `<Counter Label="..." />` shows: completion of `Label`/`OnRemove`, or a false error
   (Blazor looks for `ComponentBase` components).
4. False errors elsewhere in the file.

- `PlainSdk`: `Microsoft.NET.Sdk`; the editor may not treat `.razor` as Razor at all.
- `RazorSdk`: `Microsoft.NET.Sdk.Razor`; full Razor editor, Blazor semantics. Open it, do not build it.
