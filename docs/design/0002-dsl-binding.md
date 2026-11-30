# 0002 - DSL binding

## Status

Accepted, 2026-11-27: option H (section "Design (v1)"), chosen after eight shapes were prototyped (spike sections at the end). Implementation plan: [`plans/dsl-v1.md`](../../plans/dsl-v1.md). The sections after "Design (v1)" are the earlier stub (decisions, open questions) and the spike record the design argues from; where they disagree with "Design (v1)", "Design (v1)" wins.

Direction, 2026-11-30: authoring moves to a declarative `Render()` compiled by a source generator into the imperative `Build()` (option D; see "Spike: render generator"). Option H stays as the runtime API the generated code calls, and hand-written `Build` stays supported. Delivered: section "Render generator (v2)", plan [`plans/render-generator.md`](../../plans/render-generator.md).

## Design (v1)

Scope: a keyed `Map` in the reactive core, the platform-neutral UI layer, the web adapter with a hand-written subset of the DOM, and a `Counter`/`CounterList` sample.

### Model

- **Fine-grained, setup runs once.** A builder lambda or a component's `Build` runs once under the current owner. A binding is an effect that writes one platform property. There is no virtual tree, no diffing and no re-render.
- **Not a React model.** A virtual DOM runtime (Preact, Inferno) would cover only the web, Avalonia would need its own reconciler (as Microsoft UI Reactor wrote one for WinUI), every update would rebuild element descriptors in transpiled C#, and the reactive core would be reduced to a state container.

### Layers and packages

| Layer | Package | Knows |
|---|---|---|
| Reactive core | `Metanui.Reactive` | nothing of UI; gains `Map` and `Signal<T>.Update` |
| UI core | `Metanui.Ui` | the core and the node port; no platform type |
| Web adapter | `Metanui.Ui.Web` (v1) | `[External]` DOM types, element factories, the DOM port, the microtask scheduler |
| Avalonia adapter | `Metanui.Ui.Avalonia` (later) | native controls |

- **The port is structural and small.** `INodePort`: `CreateText`, `SetText`, `CreateAnchor`, `Insert(parent, node, anchor)`, `Remove(parent, node)`, on `object` handles, so `Metanui.Ui` stays non-generic. Elements are created by the platform factories; the port exists for text, anchors, `For`, `Show` and component content.
- **The vocabulary is the platform's own object model.** On the web, element types are `[External]` interfaces: they give C# types and completion and emit nothing, so a large vocabulary costs no bundle size. On Avalonia, the native controls are the vocabulary. Nothing wraps an element and no property type carries reactivity.
- **Proof of neutrality:** `Metanui.Ui` scenarios run against a fake port on .NET and Bun.

### Authoring shape (option H)

```csharp
Section(section =>
{
    section.ClassName = "card";
    H2(heading => Bind(() => heading.TextContent = $"Count: {count.Value}"));
    Button(button =>
    {
        button.TextContent = "+1";
        button.OnClick(() => count.Update(c => c + 1));
    });
});
```

- A builder lambda receives the typed platform element; a child created inside it attaches to it through an ambient scope. Static values are plain assignments.
- **Fused `Bind(() => target.Prop = expr)`:** the write runs in the tracked compute, at once and on every change. Use it for platform properties. A signal write there throws (spec 0001).
- **Split `Bind(() => expr, value => target.Prop = value)`:** the write runs in the apply phase, and equality skips unchanged values. Use it when the result changes less often than its sources.
- Events are extension methods (`OnClick`, `OnInput`) emitted as module functions.

### Components

- `sealed class Card : Component<Card>` with a `Build()` that runs once; children go in the `Content` render prop.
- **A prop that `Build` binds is a `Prop<T>`** (maintainer decision, 2026-11-27): a `readonly struct` holding a static value or a reader `Func<T>`, with no signal inside. `Value` returns the value or calls the reader, so a read inside a `Bind` in `Build` is tracked.
  - **Static:** an implicit conversion from `T` (`card.Title = "Solo"`); it reaches `Build` at once, with no flush.
  - **Reactive:** `View.Live(() => expr)` (`card.Title = Live(() => $"#{count.Value}")`). A lambda does not convert to a user type (CS1660), so a factory is needed. It is not a `Bind` overload: an assignment lambda has a value, so C# would pick a `Func` overload over the fused `Bind(Action)` and bind nothing. It is not `Prop.Of`: a non-generic `Prop` next to `Prop<T>` is one TS name (Metano MS0070).
  - Assigning a `Prop<T>` writes no signal, so it works in a `Create` props lambda inside a `For` item or a `Show` branch, where a signal-backed prop threw (spec 0001).
  - Emitted TS: the conversion is a static call (`Prop.__implicitFromT("Solo")`), `Live` a static call that builds one `Prop` at setup; a read is `prop.value`, a field test plus the reader call, with no allocation per update. Metano emits `equals`/`hashCode` for any struct, unused here. A written `default(Prop<T>)` or an uninitialized `Prop<T>` property is refused in TS (MS0001, Metano #851), and the emitted `$default()` reads `null`; on .NET `default` reads as `default(T)`.
- **A plain property is read-once configuration:** `Build` reads it once, right after the props lambda (spike: a later binding was lost, `Count: 1 (Start = 106)`). `Bind` (both forms) therefore throws inside a props lambda, pointing to `Live`, whether it targets a `Prop<T>` or a plain property; `Content` runs inside `Build` and is unaffected. Events stay plain delegates (`Action? OnRemove`).
- `Component<TSelf>` (`where TSelf : Component<TSelf>, new()`) provides `Create(build)` and `Create()`, called on the concrete class (`Card.Create(card => card.Title = "Hi")`). Metano 4.1.0 (#832) emits them as self-typed statics (`this: new () => TSelf`, `new this()`); the call sites bind statically to `createBuild`/`createDefault`, with no overload dispatch at run time. (Until 4.1.0 each component had its own one-line factory.)

### Control flow and mounting

- `Reactivity.Map(source, map)` and `Map(source, key, map)` in the core: keyed by `EqualityComparer<T>.Default` or a key selector, one owner per item kept across reruns, duplicate keys paired in order (Solid `mapArray` semantics on C# equality).
- `For` over `Map`, between two anchors, moving nodes instead of recreating them.
- `Show(when, then, otherwise)`: one root per branch, disposed when the branch changes.
- `View.Render(build, container, port)` returns an `IDisposable`; the web package wraps it as `WebApp.Render(build, container)` with its port and the microtask scheduler. (`View`, not `Ui`: `Ui` resolves to the namespace inside `Metanui.*`.)
- **Sample:** `samples/Metanui.Samples.Counter` (C#) and `samples/counter-web` (host). Bundle (`bun build --minify --conditions=bun`, Metano 4.0.3): 77.7 KB minified, 20.4 KB gzipped, against the adapter baseline of 72.7 / 19.2 KB; part of the difference is LINQ `Where` in `CounterList`.
- Lists are immutable snapshots in a signal (`entries.Update(list => [.. list, entry])`), diffed by key. An observable mutable list (`ReactiveList<T>`) is later work and would feed the same `For`.

### Out of v1

Avalonia, WebIDL-generated DOM types, context, analyzers, `ReactiveList<T>`, interpolated-template binding (`Bind($"Count: {count}")`; Metano 4.1.0 fixed #828, so this is now a design decision, not a blocker), the read abstraction over `Signal`/`Computed`, and js-framework-benchmark.

## Render generator (v2)

Plan: [`plans/render-generator.md`](../../plans/render-generator.md). A component writes a declarative `Render()` override; `Metanui.Ui.Generators` compiles it into `Build()` over the API above. The record of the spike behind it is in "Spike: render generator".

The sample's `CounterList`, written as `Render` (abridged: the add button is left out; each comment names what the generator emits for the line below it):

```csharp
[Ignore] // Metano #856: until Ignore is inherited from Component.Render.
protected override void Render()
{
    Section(section =>
    {
        section.ClassName = "counter-list";
        H2("Counters");

        // Text(() => ...): the text follows the list.
        P($"In list: {_entries.Value.Count}");

        // Show(...): the branch swaps when the condition changes.
        if (_entries.Value.Count == 0)
        {
            Span("No counters yet");
        }
        else
        {
            Span("Counters keep their own state");
        }

        // For(..., entry => entry.Id, ...): one counter per entry, kept while its key stays.
        foreach (var entry in _entries.Value.KeyedBy(entry => entry.Id))
        {
            Counter(label: $"#{entry.Id}", onRemove: () => RemoveCounter(entry.Id));
        }
    });
}
```

The `[Ignore]` on each override goes away when Metano #856 ships (Ignore inherited from `Component.Render`).

A component that writes `Render` is `partial` and carries `[Ignore]` on the override; the generator adds `Build` in `{Type}.Build.g.cs`, which Metano transpiles like any other source. A consumer project references the generator as an analyzer:

```xml
<ProjectReference
  Include="../../src/Metanui.Ui.Generators/Metanui.Ui.Generators.csproj"
  OutputItemType="Analyzer"
  ReferenceOutputAssembly="false"
/>
```

Members only `Render` may call carry `[RenderOnly]` and `[Ignore]`: the `Html` text shortcuts, `RenderKeys.KeyedBy`, and the stub the generator emits for each component a `Render` calls as a function. They throw `RenderOnlyException` if they run; Metano refuses a call to them from transpiled code (MS0013).

| Id | Reported by | When |
|----|-------------|------|
| MUI0001 | generator | a statement other than an expression, `if`, `foreach` or local declaration builds nodes (`for`, `while`, `try`, a bare block, a deconstructing `foreach`) |
| MUI0002 | generator | a component call has an unnamed argument, or one that names no settable property |
| MUI0003 | generator | the component, or a type it is nested in, is not `partial` |
| MUI0004 | generator | a `Render` override lacks `[Ignore]` (Metano #856: not inherited yet) |
| MUI0005 | generator | a render-only call sits in code copied as written (a lambda the generator does not read, a local declaration), so it would throw or do nothing |
| MUI0006 | generator | `KeyedBy` is used anywhere but as the source of a node-building `foreach` |
| MUI0007 | analyzer | a render-only member is called, or converted to a delegate, outside a component's `Render` override |
| MUI0008 | generator | a `return`, `break`, `continue`, `goto` or `yield` leaves the body of a `foreach` or of a dynamic `if` (that body runs as a lambda) |
| MUI0009 | generator | a component calls itself as a function (write `X.Create(...)`) |
| MUI0010 | generator | a generic component is called as a function (write `X<T>.Create(...)`) |
| MUI0011 | generator | the source of a node-building `foreach` is not an `IReadOnlyList<T>` (materialise it, for example with `ToList()`) |
| MUI0012 | generator | `Render` contains a preprocessor directive, which the statement-by-statement rewrite cannot keep |
| MUI0013 | generator | a `foreach` variable has an explicit type that converts each item (`foreach (double d in ints)`); `For` would pass the item's own type |
| MUI0014 | generator | the items of an unkeyed `foreach` may be null, so they cannot be their own keys (use `KeyedBy`) |

The rules the generator applies:

- **Bindings.** An expression is dynamic when it reads `Value` of a `Signal`, `Computed` or `Prop` outside a lambda (plain, `?.Value`, or a property pattern); a read inside a called method is not seen. A dynamic write to a property of a builder-lambda parameter (`box.Text = ...`) becomes `Bind`; any other assignment is copied as written. Dynamic text becomes `Text(() => ...)`, and a dynamic value for a `Prop<T>` property of a called component becomes `Live(...)`.
- **Control flow.** An `if` on reactive state becomes `Show` (the `else`, or an `else if`, is its other branch); an `if` on anything else stays an `if`. A `foreach` that builds nodes always becomes `For`, keyed by the item or by `KeyedBy(key)`.
- **Generated code.** `View` members are called fully qualified, so a component member named `Show` or `Text` cannot capture them. Copied usings keep their scope (a using inside a namespace stays inside it). The file enables nullable annotations only: copied code keeps its warnings in `Render`, not twice. A component stub throws `RenderOnlyException`.

Known limits, for the next round:

- **Children of a called component.** `Card(content: () => { Label("x"); })` is MUI0005: the generator does not read a `Content` lambda as a render body, so children are written with the builder API or the component is mounted with `Card.Create(...)`.
- **Not rewritten:** an indexer write (`box.Attributes["x"] = ...`) never becomes a binding; `nameof(signal.Value)` counts as a reactive read; an `out var` declared in a dynamic `if` condition is out of scope in the branches.
- **Tooling:** no `#line` mapping, so an error in copied code is reported in `Render` and again in the `.g.cs`; a component called through a `using` alias is not recognised; once `Render` calls `Card(...)`, the name `Card` in an expression elsewhere in that class binds to the stub method (write `global::...Card` there).

## Decisions taken

### The root as an object

`Reactivity.CreateRoot()` returns an `IDisposable` scope with `Run<T>(Func<T>)`, which can be re-entered. This covers owner capture (Solid `getOwner`/`runWithOwner`) for event handlers and async continuations. The callback `Root` stays as the low-level form.

- **Public type.** The scope is a public `RootScope` (working name). `RootNode` stays internal: the scope exposes only `Run` and `Dispose`, not the node's members.
- **`IDisposable` on the web.** Metano maps `IDisposable` since 3.3.0 (#800) and emits native `using` with `[Symbol.dispose]()` since 4.0.0; `Reactivity.Effect` already returns one. `IAsyncDisposable` is still MS0001, which matches the decision to keep the scope synchronous.
- **The callback `Root` overloads.** The MS0063 `NoWarn` is gone (#799): the void overload is pinned as `rootVoid` in TS. Whether `CreateRoot` replaces the overloads is still open.
- **Re-entrant `Run` rules are open.** See "Re-entrant `Run`" below.

### Users rarely see roots

- `View.Render(App, container, port)` (`WebApp.Render(App, container)` on the web) creates the app root.
- `For` runs each item under the per-item scope owner of `Map` (an owner that is not a root), and `Show` creates one root per branch.
- Components run under the current owner and are not roots.
- Roots that users create are for long-lived state outside the UI.

### Disposal stays synchronous

Disposal is `IDisposable`, not `IAsyncDisposable`, matching Solid 2. Async support (async computeds, `isPending`, possibly async cleanups) belongs to the async phase. Spec 5.4 reserves the flag bits for it.

Metano agrees with this direction: `IAsyncDisposable` gives MS0001 in 3.x.

### No implicit conversion, no combining operators

The core ships no `implicit operator T` and no combining operators. `.Value` stays explicit (spec 6.1).

## Open questions

- **Context.** Should context be resolved through the owner chain, as in Solid? What is the lookup cost on the hot path, and how does it cross a `For` item root?
- **Read abstraction.** Is there a common read abstraction over `Signal<T>` and `Computed<T>`? Interface dispatch is banned on hot paths (spec 5.3). A shared generic base class does not fit: the node hierarchy (`ReactiveNode`, `SignalNode`, `OwnerNode`, `ComputedNode`) is non-generic on purpose, because the flush queues and the graph walks work on it, and `Signal<T>` already derives from `SignalNode` while `Computed<T>` derives from `ComputedNode`. A common generic base would make that hierarchy generic. The real options, to measure on Bun and V8:
  1. a generic constraint (`TSource : IReadable<T>`). .NET specialises generic code only for value-type arguments, so with the node classes the call is still an interface dispatch; TS has no specialisation at all. Measure before relying on it;
  2. a wrapper struct over either node, with a type test or a stored delegate per read;
  3. a virtual `Value` on a non-generic base. The base cannot name `T`, so the read returns `object` (boxing for value types on .NET) or is a generic virtual method, and costs a virtual call per read.
- **Context per owner.** If context is resolved through the owner chain, where does it live? A field on `OwnerNode` adds a slot to every computed, effect and root, which costs creation time on V8 (handoff F2, node layout). A side table or a context node that only some owners carry must be compared on `createComputations`.
- **Derived values.** A lambda does not convert to `Prop<T>` (CS1660); v1 uses `Live(() => ...)` for props and `Text(() => ...)` for text. Is there a cheaper spelling? (Still open; the prop model itself is settled, see the next two questions.)
- **Props to custom components.** *Answered in v1:* a prop that `Render` binds is a `Prop<T>` (static value or `View.Live` reader), read, and therefore bound, in the child; no signal is passed.
- **Element API.** Generated from WebIDL/webref and Avalonia metadata, or hand-written per platform?
- **Analyzers.** How are reactive reads outside a tracking scope, and missing keys in `For`, reported?
- **Effect handle.** *Answered in v1:* `Bind` returns the effect's `IDisposable` handle, which disposes the binding before its owner does; owners still dispose it otherwise.

### Re-entrant `Run`

Each rule needs a scenario before `CreateRoot` lands. The target scenario is named after each question.

- **Signal writes.** A root created under a computation is `UnderComputation`, and a write in its body throws (spec 4.2). A scope created during a component's setup, inside an effect compute, would therefore reject every write its event handlers make through `Run`. Solid 2.0.4 rejects a write whenever the current owner is set and is not a leaf scope (`setSignal` checks `context`, `CONFIG_CHILDREN_FORBIDDEN` and `disposalDepth`); `runWithOwner` only swaps `context`, so a write inside it throws too. That check exists only in the dev build: the prod build has no guard. Options: `Run` keeps the rule (handlers write outside `Run`), or the rule is evaluated against the creation context and not the scope's ancestry. Target scenario: `WriteInsideRunOfScopeCreatedUnderComputation`.
- **`ActiveApply`.** `Run` called from an effect's apply: does it clear `ActiveApply`, so `OnCleanup` registers on the scope and not on the apply? Target scenario: `RunFromApplyRegistersCleanupOnScope`.
- **Disposed scope.** `Run` on a disposed scope: throw, run with no owner, or run and leak (Solid 2.0.4 runs and reports `RUN_WITH_DISPOSED_OWNER`, a warning). Target scenario: `RunOnDisposedScope`.
- **Children per `Run`.** Each `Run` attaches what it creates to the scope, and nothing disposes it before the scope itself. A handler that creates a computed on every click accumulates them. Decide whether `Run` disposes the previous run's children, or document the leak. Target scenario: `RepeatedRunAccumulatesChildren`.
- **Errors outside a flush.** An exception thrown by `Run`'s body outside a flush: does it go to the nearest error boundary above the scope, or escape `Run`? Target scenario: `RunErrorOutsideFlushReachesBoundary`.

## Layering

*Historical: this was the first sketch, before "Design (v1)". The delivered layering is the table in "Layers and packages"; where they disagree, "Design (v1)" wins.*

- **Renderer port.** The delivered port is `INodePort`: `CreateText`, `SetText`, `CreateAnchor`, `Insert` and `Remove` on opaque node handles. Elements are not created through the port: each platform exposes its own typed factories (`Div`, `Button`, ...) and properties are plain assignments inside `Bind`, so there is no "create element", "set property" or "bind event" operation. The DOM and Avalonia adapters implement `INodePort` and an `IFlushScheduler`. The core knows nothing of either.
- **Public core API only.** The DSL and the renderers are separate packages, and Metano emits no `InternalsVisibleTo` across TS packages (#770: internal types are not exported from barrels). They can use only the public core API, so whatever they need, owner capture included, must be public.

## Options to compare

From spec 6.1:

1. **`Prop<T>`.** A single input type, implicit from `T` and from `Signal<T>`/`Computed<T>`. Cost to measure: an allocation per binding if `Prop<T>` is a class, or its size if it is a struct.
2. **Per-component invalidation.** Bindings mark their component dirty, and the component copies signal values into the platform elements on update. Signals passed as props are read, and bound, in the child.
3. **Metano lazy arguments.** A parameter attribute that emits an argument as `() => expr`. It needs a Metano feature request, and it must stay framework-agnostic.

```mermaid
flowchart LR
  S[Signal / Computed] --> B{binding form}
  B -- Prop of T --> E1[effect per bound property]
  B -- invalidation --> E2[effect per component]
  B -- lazy argument --> E3[effect per bound argument]
  E1 --> P[platform element]
  E2 --> P
  E3 --> P
```

Criteria for the comparison:

- allocations per binding and per update;
- readability of the C# DSL;
- what Metano emits for each form (closures in hot paths are a Metano issue);
- the js-framework-benchmark operations.

## Spike: counter (2026-11-26)

Throwaway prototype on branch `spike/dsl-counter`: `spikes/Metanui.Spike.Counter` (C#, transpiled by Metano 4.0.0) and `spikes/counter-web` (Bun host). A counter with a derived value, written as:

```csharp
var count = Reactivity.Signal(0);
var doubled = Reactivity.Computed(() => count.Value * 2);

return Html.Element(
    "div",
    Html.Element("h1", Html.Text(() => $"Count: {count.Value}")),
    Html.Element("p", Html.Text(() => $"Doubled: {doubled.Value}")),
    Html.Button("-1", () => count.Value--),
    Html.Button("+1", () => count.Value++)
);
```

`Html` creates each DOM node once; only the parts passed as `Func<T>` get an effect that writes the node in the apply phase. Verified in Chrome: renders, `+1` x3 then `-1` gives 3/6 then 2/4, no console error.

What it taught:

- **DOM interop works with `[External]` interfaces** (`Node`, `Text`, `HTMLElement`, `Document`) and an `[External, NoContainer]` static class for the globals (`document`, `queueMicrotask`). The emitted TS uses the lib.dom names directly, with no import and no wrapper; strict tsc with `lib: DOM` is clean. Hand-writing these shapes does not scale (see "Element API" above).
- **Reactive reads as `Func<T>` read well and cost one effect per binding.** An overload pair `Text(string)` / `Text(Func<string>)` becomes the fast paths `textString` / `textFuncOfString`, and call sites bind to them directly, with no dispatcher.
- **`int` arithmetic is emitted with .NET semantics:** `count.Value++` becomes `(count.value + 1) | 0` and `* 2` becomes `Math.imul`. Correct, but a cost on numeric hot paths; the DSL should not push users to `int` math in bindings by accident.
- **`[ModuleEntryPoint]` needs `[NoContainer]`**, and the generated package declares `sideEffects: false`, so a bundler may drop top-level code. The host calls `CounterApp.Main()` explicitly instead.
- **Web packaging gap:** the generated packages export TS sources only under the `bun` condition (`dist` is not built). Bun's HTML dev server bundles for the browser without that condition, so the spike bundles with `bun build --conditions=bun`. A real web target needs a `dist` build or an explicit condition in the app bundler.
- **Size:** the bundle is 31.8 KB minified, 8.2 KB gzipped. Most of it is metano-runtime: ten exception classes, equality, the default comparer, reflection and the disposable helper, pulled in by the reactive core (comparers, `InvalidOperationException`, `IDisposable`). Worth a pass before a js-framework-benchmark comparison.
- **Scheduler:** the web adapter is a three-line `IFlushScheduler` over `queueMicrotask`, in C#. The first apply of a binding needs a flush, so mounting relies on the scheduler; with the manual scheduler nothing would paint.

## Spike: DSL shapes (2026-11-26)

Throwaway prototype `spikes/Metanui.Spike.Dsl` + `spikes/dsl-web`: the same app (counter, reactive class, a `Badge` class component with a reactive prop) in seven shapes, side by side (B, the builder lambda, became G). All of them work in Chrome, except G's form 4b on the web (Metano #828). Reference: Microsoft UI Reactor is a React model (class `Component`/`Component<TProps>` with `Render()`, hooks such as `UseState`, a virtual tree and reconciler), with positional factories (`Button("+", onClick)`, `VStack(8, a, b)`) plus fluent modifiers; its samples show the inversion (`.Padding(...).Grid(row: 0, column: 0)` after a whole child block).

| Shape | Source | Emitted TS | Verdict |
|---|---|---|---|
| A. Props object `P(new Props { Class = Bind(() => …) }, "x")` | A lambda cannot convert implicitly to `Prop<T>` (CS1660, verified), so reactive props need `Bind(...)`; every attribute is a property | On Metano 4.0.1, one IIFE plus `Object.assign` per element; on 4.0.2, comma expressions over hoisted `let` temporaries | Rejected |
| C. Attribute list `P(Class(() => …), "x")` | HTML order; `T`/`Func<T>` overloads pick static or reactive; strings convert to text | Straight calls (`classFuncOfString`), no closure beyond the user's | Lead candidate |
| D. Collection initializer `new P(Class(...)) { "x" }` | Reads like markup, but `new` everywhere and one class per element | On Metano 4.0.1, one IIFE per element; on 4.0.2 (#804), a hoisted `const` plus `add` calls, no closure | Viable since Metano 4.0.2; alternative to C |
| E. Fluent `P("x").WithClass(() => …)` | Typed per element, discoverable; attributes after children (inverted for large trees) | Straight calls | Kept for element-specific escape hatches |
| F. Grouped `Bind(P(), () => [TextContent(...), ClassName(...)])` | Groups several properties under one effect | Each run allocates the array and setters and rewrites every property of the group | Possible optimisation (fewer effect nodes), not the default |
| G. Builder lambda `P(p => { p.TextContent = ...; p.ClassName <<= () => ...; })` | Typed per element, element refs for free, setup code inline; children attach through an ambient scope; attributes and children are statements, so the tree reads less like markup | One closure per element at setup; with `Bindable<T>` properties every static write and every apply of forms 1–2 allocates a wrapper | Viable; the binding forms below need care |

Option G binding forms (maintainer's proposal; C# semantics checked in a standalone probe, then in the spike):

1. `Bind(count, value => p.TextContent = $"...{value}")`: works. Explicit source, so the dependency is declared twice (source and body).
2. `Bind(count, () => p.TextContent = $"...{count.Value}")`: works; the body runs untracked, so a signal read in the body but not declared as the source never updates the element (the dependency-list footgun of React's `useEffect`).
3. `p.ClassName <<= () => ...`: works only through a static `operator <<` plus the property setter (`p.ClassName = p.ClassName << f`). C# 14 instance compound operators are never applied to a property receiver (CS0019 with a setter, CS0200 without one). Needs every property typed `Bindable<T>`, and the right side must be a lambda to be reactive; it is sugar for form 4a.
4. `p.TextContent = Bind($"...{count.Value}")` cannot be reactive: the hole is evaluated before the call, so an interpolated string handler receives the `int`. `Bind(() => $"...")` (4a) works through an implicit `Binding<T>` → `Bindable<T>` conversion. `Bind($"...{count}")` (4b) works on .NET through a custom `[InterpolatedStringHandler]` that keeps signal holes live, but Metano 4.0.2 emits a template literal and passes a string (#828); and `{count}` vs `{count.Value}` silently decides between live and frozen.
5. A fused `Bind(() => p.TextContent = ...)` next to `Bind<T>(Func<T>)` silently binds to the `Func` overload (the assignment has a value), so it returns a reader and binds nothing. The two need different names.

Custom components, C vs G (the same `Card`: title static or reactive, reactive `Highlighted`, `OnClose`, child content; both work in Chrome):

| | C (`CardC`, constructor props) | G (`CardG`, `Bindable<T>` properties) |
|---|---|---|
| Author code (lines, no blanks or comments) | 15 | 19, plus a one-line factory (gone since Metano 4.1.0, #832) |
| Consumer code for two cards | 20 | 31 |
| A static prop value | Wrapped: `title: () => "x"` | Plain: `card.Title = "x"` |
| A reactive prop value | `title: () => $"..."` | `card.Title = Bind(() => $"...")` |
| Optional props | Defaults before `params`; skipping one forces named arguments, and the children then need `content: [...]` | Free: unset properties keep their default |
| Adding a prop | A constructor parameter; positional callers break | One property |
| Forwarding a prop to an element | Wrap or call it (`Text(title)`) | Assign it (`heading.TextContent = Title`) |
| Setup allocations | One `AttributePart` and closure per attribute, one array per element | One `Bindable` per static value, one closure and one scope per element |

- Metano 4.0.2 emits a named `params` argument given as an array (`content: [P("x")]`) as one rest element, so the callee receives a nested array (strict tsc TS2345; Metano #829). The spike passes the skipped optional prop positionally instead.
- G's `Mount` collects the children in a detached `div` before `Render` runs, so the content gets a wrapper element; the renderer port's insert-before-anchor removes it.

Option H (maintainer's proposal): builder lambdas over the platform element itself (`[External]` DOM types, so the web emits no wrapper: `section.className = "variant"`), plain properties everywhere, and bindings as effects that write them. Checked in Chrome:

- Three binding forms work on elements: `count.BindTo(value => p.TextContent = ...)` (one explicit source), split `Bind(() => expr, value => p.TextContent = value)` (the write runs in the apply phase of the flush), and fused `Bind(() => p.TextContent = $"...")` (the write runs in the tracked compute, at once and on every change).
- Component props backed by signals (`public string Title { get => _title.Value; set => _title.Value = value; }`) take a static assignment or a split `Bind` from the consumer and react inside `Render`.
- A fused `Bind` that writes a signal-backed prop throws ("Writing to a signal inside a computation is not allowed", spec 0001); the failed effect stays subscribed and throws again, out of the flush, on every change of what it read.
- A plain prop (`public int Start { get; set; }`) bound with a split `Bind` silently loses the value: `Render` reads the default before the first apply, which runs at the end of the flush; the counter showed `Count: 1 (Start = 106)`. With G's `Bindable<T>`, binding a plain-typed prop is a compile error instead.
- A generic `Component<TSelf>.Use(build)` calling `new TSelf()` does not transpile (MS0019: TypeScript erases the type parameter; Metano #832 proposes `new this()`), so each component exposed a one-line factory until Metano 4.1.0 fixed it (see Components above).

Option H, `Counter` and `CounterList` (smoke test `spikes/dsl-web/counter-list.smoke.test.ts`, on a fake DOM, because the browser extension was offline):

- `Counter` (label prop, own count, remove callback) works standalone.
- `CounterList` adds counters through a keyed `For`, but a keyed list cannot be built on the Phase 1 core alone. An item root created in an effect's apply is rejected ("the apply has no owner"); created in the compute, it is owned by the effect and disposed when the compute runs again (probed: two reruns, two disposals). Adding a counter therefore kills the earlier counters' bindings while their rows stay in the DOM. `For` needs a core primitive: Solid's `mapArray` (per-item owners kept across runs), or an owner the list keeps and runs item roots under. The list test is marked `test.failing` until then.
- Two `count.Value++` in the same tick count once: a read after a write returns the committed value until the flush (spec 0001, Solid 2.0). Real clicks flush in between; a handler that writes twice needs a read-modify-write helper (Solid 2.0's function setter), which the core does not have yet.
- A component body runs inside the list's computation, so a signal write in `Render` throws, as in Solid 2.0.

Other findings:

- A base class with an implicit conversion that creates a subclass forms an import cycle (MS0005, a real ESM TDZ hazard); the subclass is nested in the base.
- Class components with constructor props work; a reactive prop is a `Func<T>`. Records were not used for props: Metano gives them .NET value semantics, which a fine-grained renderer never uses.
- Metano 4.0.2 (#804) shrank the whole gallery bundle from 55,503 to 51,618 bytes minified (13,000 to 12,713 gzipped), all of it from options A and D; the other variants emit the same code.
- Strict `tsc` over the spike output fails on two Metano defects that 4.0.1 already had: a cross-project reference to an `[External]` interface emits `import type` from a subpath the referenced package does not export (#826), and `$runtimeType` assigns a class with a private constructor to `ClassType<T>`'s public `ctor` (#827). Bun erases the type import, so the bundle works.
- The spike's `Part.AttachTo(HTMLElement)` is DOM-bound. The real layering puts a platform-neutral renderer port under the DSL (see "Layering").

## Spike: render generator (2026-11-27)

Branch `spike/render-generator` (not merged; plan and recap in `plans/spike-render-generator.md` on that branch). Question: can a Roslyn source generator turn a declarative `Render()` into the imperative `Build()` of option H, on .NET and, through Metano, on the web? Answer: yes. The maintainer chose option D on 2026-11-30.

Option D, as written in the spike's `CounterList`:

```csharp
[Ignore] // Metano #856: until Ignore is inherited from Component.Render.
protected override void Render()
{
    Section(section =>
    {
        section.ClassName = "counter-list";
        P($"In list: {_entries.Value.Count}");   // dynamic: becomes Text(() => ...)

        if (_entries.Value.Count == 0)            // dynamic condition: becomes Show(...)
            Span("No counters yet");
        else
            Span("Counters keep their own state");

        foreach (var entry in _entries.Value)     // becomes For(...), keyed by the item
            Counter(label: $"#{entry.Id}", onRemove: () => RemoveCounter(entry.Id));
    });
}
```

- `Component<TSelf>` gets an abstract `Build()` (what `View.Mount` calls) and an `[Ignore] protected virtual void Render()` (the declarative source). The generator emits `Build` into a `{Type}.Build.g.cs` partial; hand-written components may still override `Build`.
- The generator is split front-end (C# `Render` reader) → IR (render nodes) → back-end (calls into the runtime API), so another front-end (Razor, or a language of our own) can be added later without touching the back-end.
- Dynamic rule: an expression is dynamic when it reads `.Value` of a `Signal`, `Computed` or `Prop` outside a lambda. A dynamic assignment becomes `Bind`, dynamic text becomes `Text(() => ...)`, a dynamic component prop becomes `Live(...)`; static expressions are written once. A dynamic `if` becomes `Show` (the `else` is its other branch); a static `if` stays an `if`. A `foreach` that builds nodes becomes an item-keyed `For`.
- Components are called as functions with named arguments. The generator emits a never-called `[Ignore]` stub per component into each consuming partial (class members win over namespace types in name lookup), so the call gets completion and type checks; the generated `Build` calls `global::...Counter.Create`.
- Diagnostics: MUI0001 (a `while`/`for`/`do`/`switch` that builds nodes), MUI0002 (an unnamed or unknown component argument), MUI0003 (a `Render` override in a non-`partial` class).
- Metano 4.1.0 transpiles the generated `.g.cs`; the `[Ignore]`d `Render`, the text-shortcut stubs (`Html.Span(string)`, ...) and the component stubs are not emitted, and Metano does not flag stub calls inside the ignored `Render`. `[Ignore]` is not inherited yet, so every override repeats it (Metano #856). Metano re-runs generators in its own workspace and does not see MSBuild `-p:` properties (#857); generator options go in the project file.
- A flat, Solid-style emission (detached elements, explicit parent, no closure per element) was measured against the builder emission on a fake DOM (mount and dispose 10,000 counters): no measurable difference, and the bundle grew 177 bytes. The back-end targets the builder API; the generator's value is ergonomics, not speed.
- Not validated: Razor as a front-end (editor check projects in `spikes/razor-editor` on the branch). Deferred: a TSRX-like language of our own; the parser is weeks of work, but editor support for embedded C# needs a projection language server, and C# has no Volar equivalent.
- Open for the real plan: an incremental pipeline keyed per component (the spike reprocesses the whole compilation), the `foreach` key syntax, the element tag convention, the supported `Render` subset, generator tests, and web debugging (no source maps, so it lands in the generated `Build`).

## Inputs

- Spec: [0001-reactive-core.md](0001-reactive-core.md), especially 5.3 (hot path), 5.4 (async room) and 6.1 (binding options).
- Metano audit: [0001-reactive-core-ts-audit.md](0001-reactive-core-ts-audit.md).
- Handoff: [../handoff.md](../handoff.md), for the Metano state and the next steps.
- Plan: [../../plans/metano-3.2-effect-handle.md](../../plans/metano-3.2-effect-handle.md), Task 4.
