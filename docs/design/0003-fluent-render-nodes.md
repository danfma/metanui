# 0003 - Fluent render nodes

## Status

Accepted, 2026-11-30: the maintainer chose the fluent form as the primary way to write elements in `Render`, after the `spike/fluent-nodes` spike. It extends the render generator (0002, "Render generator (v2)") and changes none of the runtime API. Plan: [`plans/fluent-render-nodes.md`](../../plans/fluent-render-nodes.md).

Decisions taken on the open questions (2026-11-30):

- **Modifiers exist only in `Render`.** They are `[Ignore]` and rewritten by the generator. A hand-written `Build` keeps the builder lambda, so `Prop<T>` is not needed as the single parameter type.
- **Attributes are declared with `[HtmlAttribute]`.** `.Attr` and `.Data` cover any other name; the DOM catalog stays an alternative for later.
- **Boolean attributes:** `true` adds the attribute (empty value), `false` removes it.
- **Styles:** only the open `.Style(name, value)`. Typed style modifiers are out of scope.
- **Reactive values** reach a modifier through `IReadable<out T>` (2026-12-01), a covariant read interface in `Metanui.Reactive` that `Signal<T>` and `Computed<T>` implement: a `Signal<string>` fits a `string?` modifier with no nullability warning, and one overload replaces two. Cost: one interface descriptor in the bundle (+186 B minified, +12 B gzip on the sample); reads stay direct property accesses.
- **Events** keep the signature their extension declares. **A platform-neutral attribute declaration** waits for the Avalonia adapter.

## Summary

The proposal makes the hybrid form the primary way to write elements in a component's `Render`:

- A node is configured with fluent modifiers.
- Children go in a `using` block.
- `if` and `foreach` stay statements (option D).

Two source generators make it work:

- **Node surface generator:** emits a render-only fluent API from the platform's element types. It covers properties, attributes, styles and events, and each takes a plain value, a signal, a computed or a reader.
- **Render generator** (it already exists): rewrites node chains into the existing builder-lambda `Build`.

Nothing new runs at run time, and nothing new reaches Metano.

```csharp
[Ignore] // Metano #856: until Ignore is inherited from Component.Render.
protected override void Render()
{
    using (Section().ClassName("counter-list"))
    {
        H2("Counters");
        P($"In list: {_entries.Value.Count}");
        Button().TextContent("Add counter").OnClick(AddCounter);

        if (_entries.Value.Count == 0)
        {
            Span("No counters yet");
        }

        foreach (var entry in _entries.Value.KeyedBy(entry => entry.Id))
        {
            using (Card(title: $"#{entry.Id}"))
            {
                Counter(label: "count", onRemove: () => RemoveCounter(entry.Id));
            }
        }
    }
}
```

## Evidence from the spike

Branch `spike/fluent-nodes` (commit 109d17b, on top of `spike/using-scope` e5e864c); notes in `spikes/USING-SCOPE.md`. Not reviewed, and not to be merged as is.

- The fluent form emits a `Build` byte-identical to the builder-lambda form. A generator test, `UsingScopeSpikeTests.AFluentNodeEmitsTheSameBuildAsABuilderLambda`, asserts this.
- On the sample, `Render` shrinks from 35 to 20 lines for `Counter` and from 31 to 25 for `CounterList`. A button goes from 5 lines to 1.
- The bundle is byte-identical to `main`: 77,903 B minified, 20,499 B gzip. The runtime TS of `metanui-ui` and `metanui-ui-web` is unchanged.
- Tests: .NET 226, Bun 222.
- The spike also showed the cost of writing the scope with an `out` parameter (`using (Div(out var row))`): it brings no gain, with the same line count. That form is dropped.

## Syntax

### Elements

| Form | Meaning |
|---|---|
| `Button().TextContent("Add").OnClick(Add);` | A leaf element: one statement, configured by its modifiers. |
| `using (Section().ClassName("list")) { ... }` | An element with children: the block builds its children. |
| `using (var list = Section().ClassName("list")) { ...; list.Hidden(_empty); }` | The same, with a name. Inside the block, a modifier statement on the variable (`list.X(...);`) configures the element. The variable is the node, never the platform element. |
| `Span("text")`, `P($"Count: {n.Value}")` | Text shortcuts, unchanged (0002). |
| `Div(div => { ... })` | The builder lambda, unchanged: the escape hatch when code needs the real platform element (a third-party API, a measurement). |

A node factory takes no argument: `Section()`. A modifier returns the node, so modifiers chain. Modifiers apply in call order before the children, which avoids the "inversion" that rejected shape E in the 0002 spike.

### Modifiers and their value forms

Every modifier that sets a value has three overloads, all generated:

| Argument | Example | Emitted in `Build` |
|---|---|---|
| a value, `T` | `.ClassName("row")`, `.TextContent($"{n.Value}")` | The usual rule (0002): a write when it reads no reactive state, a `View.Bind` when it reads `.Value` outside a lambda. |
| `IReadable<T>` (a `Signal<T>` or a `Computed<T>`) | `.TextContent(name)`, `.Hidden(isEmpty)` | `View.Bind(() => el.TextContent = name.Value)` |
| `Func<T>` | `.TextContent(() => Format(n.Value))` | `View.Bind(() => el.TextContent = Format(n.Value))`: an expression-bodied lambda is inlined, and any other reader is called. |

A `Signal`/`Computed` or reader argument that is not a plain name (a call, a conditional, a block lambda) is evaluated once, before the binding, as C# evaluates an argument: `.ClassName(_on.Value ? _a : _b)` picks its cell once. To choose a cell reactively, pass a reader: `.ClassName(() => (_on.Value ? _a : _b).Value)`. A plain value with no reactive read is written once, and `null` picks the plain-value form.

A reader is the way to force a binding for state the generator cannot see, such as a read inside a called method (0002: "a read inside a called method is not seen").

Event modifiers take the handler as the event extension declares it, and are called on the element as written: `.OnClick(Add)` becomes `el.OnClick(Add);`.

### Children of a component

`using (Card(title: "Hi")) { ... }` passes the block as the component's `Content` render prop:

```csharp
global::App.Card.Create(__node0 =>
{
    __node0.Title = "Hi";
    __node0.Content = () => { /* the block, read as a render body */ };
});
```

This closes the 0002 known limit "children of a called component". The block is read like any `Render` body: nodes are rewritten, and `if` and `foreach` work. To make this possible, the component stub the render generator emits returns a disposable node instead of `void`. A component with no `Content` property (none settable) reports a diagnostic if it is given a block.

### What does not change

`if` and `foreach` (with `KeyedBy`), components called as functions, the reactive-read rule, MUI0001-MUI0014, `[Ignore]` on `Render`, and hand-written `Build`.

## Source generation

### Node surface generator (new)

It is triggered by `[RenderNodes]` (in `Metanui.Ui`, `[Ignore]`) on a class of element factories such as `Html`. That class must be `partial`, and the generator reports a diagnostic when it is not. It runs in the platform assembly (`Metanui.Ui.Web` references `Metanui.Ui.Generators` as an analyzer). The render generator reads its output as metadata from that assembly, because generators do not see each other's output within one compilation.

Every emitted member carries `[global::Metano.Annotations.Ignore]`; the factories also carry `[RenderOnly]`.

1. **Node factories.** For each public static `void F(Action<TElement>)` on the class, it emits `public static TElementNode F()` in a generated `partial` part of the same class. The factory throws `RenderOnlyException`.
2. **Node interfaces.** For each element type, it emits `public interface TElementNode : IDisposable`. Interfaces are flat: no inheritance between nodes, and every method returns the node's own type, so chains keep the concrete element (`Button()` stays a button node). Each interface contains:
   - **Property modifiers:** one per settable property of the element type and its base interfaces, in the three forms above.
   - **Attribute modifiers:** see below.
   - **Style modifiers:** see below.
   - **Event modifiers:** one per public `void` extension method in the factory class's namespace whose first parameter accepts the element (`HtmlEvents.OnClick(this HTMLElement, Action)`), minus that first parameter.
3. **XML docs.** Each generated member copies the summary of the property or extension it maps to, so completion shows the DOM documentation.

### Attributes through source generation

Today modifiers exist only for properties the hand-written `[External]` DOM interfaces declare: `TextContent`, `ClassName`, `Disabled`, `Value` and `Checked`. Attributes are the bulk of HTML (`id`, `title`, `href`, `aria-*`, `data-*`, `role`), and writing them by hand is tedious. The proposal is to generate them from declarations:

- **Typed attributes are declared once and generated everywhere.** A declaration on the factory class or on an element interface, for example:
  ```csharp
  [RenderNodes]
  [HtmlAttribute("id")]
  [HtmlAttribute("title")]
  [HtmlAttribute("role")]
  [HtmlAttribute("aria-label", Name = "AriaLabel")]
  [HtmlAttribute("href", On = typeof(HTMLAnchorElement))]
  public static partial class Html { ... }
  ```
  - Each declaration produces a modifier in the three forms on every node it applies to: all nodes, or only those listed in `On`.
  - The modifier is named after the attribute in PascalCase, unless `Name` sets it (`AriaLabel`).
  - The value type is `string` unless declared otherwise.
  - The render generator rewrites the modifier to `el.SetAttribute("aria-label", value)`, bound when dynamic.
- **Open attributes:** `.Attr("data-id", value)` and `.Data("id", value)`, in the same three forms, for names that have no typed modifier.
- **Styles:** `.Style("color", value)` in the three forms, rewritten to `el.Style.SetProperty(name, value)`. Typed style modifiers (`.Color(...)`) are an open question; see below.
- **Runtime prerequisites:** `HTMLElement` gains `SetAttribute`, `RemoveAttribute` and `Style` (with `SetProperty`) in the hand-written `[External]` interfaces, which are emitted as plain DOM calls. A `null` value for an attribute modifier removes the attribute.
- **Alternative to weigh in the plan:** generate the `[External]` DOM interfaces themselves from a catalog (an `AdditionalFiles` JSON listing elements, properties and attributes, possibly derived from the TypeScript DOM lib). That gives broader coverage in one step, at the cost of a catalog to maintain. The `[HtmlAttribute]` route is enough for the first phases.

### Render generator changes

- **A node chain** `F().A(a).B(b)` (a root no-argument node factory, then modifier calls) is read as `F(x => { modifiers in order; children })`.
  - A property modifier becomes an `AssignNode`.
  - An attribute or style modifier becomes a `SetAttribute` or `SetProperty` call. It is bound when dynamic, with the same value rule as a property.
  - An event modifier is copied as a call on the element.
  - The builder parameter is the `using` variable name when there is one (escaped names kept, as `@class`); otherwise it is a fresh `__scopeN`.
- **Scopes:** `using (var x = chain) { ... }`, `using (chain) { ... }`, and a chain alone as a statement (a leaf).
- **Modifier statements** on the scope variable inside its block (`x.A(a);`) are read as modifiers of that element.
- **Component scopes:** `using (Component(args)) { ... }` sets `Content` from the block, as described above.
- **Classification:** the node factory root is a render-only call, so MUI0005 and MUI0007 cover it. A chain left in code the generator copies as written (a lambda it does not read) is MUI0005, as today.

### New diagnostics (numbers indicative)

| Id | When |
|---|---|
| MUI0015 | A class marked `[RenderNodes]` is not `partial`. |
| MUI0016 | A component given a children block has no settable `Content`. |
| MUI0017 | A `using` scope variable is used other than as a modifier receiver (passed along, stored, compared): in `Build` it would be the platform element, with a different type. |
| MUI0018 | A `using` declaration (`using var x = Div();`) is used for a node. Its scope is the rest of the block, so the children would be ambiguous. Use the parenthesised form. |

## Platform neutrality

`[RenderNodes]` and the generator know nothing about the DOM. They read builder factories, element types, settable properties, event extensions and `[HtmlAttribute]`-like declarations, so an Avalonia factory class gets the same fluent surface from its control types. The attribute declaration is platform-specific (`HtmlAttribute`); a platform-neutral shape (`[NodeAttribute(...)]` with a platform writer) is an open question.

## Cost

- **Run time and bundle:** none. Node factories, node interfaces and their overloads are `[Ignore]`, so Metano never emits them, and the rewritten `Build` is the builder form already on `main`. The spike measured a byte-identical bundle.
- **Compile time:** one more generator in the platform assembly, run once per change of the factory class or the element interfaces.
- **Overloads:** three per property, attribute and style modifier. They exist only for the C# compiler, so there is no Metano overload dispatcher (#852) and no TS cost. A `Prop<T>`-based single overload, with an implicit conversion from `Signal<T>`, is **not** needed; it would only matter for fluent modifiers that run at run time, which this design does not have.
- **Two ways to write an element** (fluent and builder lambda): the docs present fluent as the primary form and the lambda as the escape hatch. The equivalence test keeps both emitting the same `Build`.

## Suggested phases

1. **Harden the node surface.**
   - Port `NodeSurfaceGenerator` from the spike, with reviewers.
   - Add XML docs on the generated members and MUI0015.
   - Add incremental pipeline tests.
   - Port the render generator's chain and scope reading with MUI0017 and MUI0018, and the equivalence tests.
2. **Attributes and styles.**
   - Add `[HtmlAttribute]`, `.Attr`, `.Data` and `.Style`.
   - Add the `SetAttribute`/`Style` members to the `[External]` DOM interfaces.
   - Add emission tests, including the dynamic forms and `null` removing an attribute.
   - Add a Bun test on the fake DOM; the fake DOM needs attributes and style.
3. **Component children.**
   - Make the component stub return a node, and set `Content` from a `using` block.
   - Add MUI0016.
   - Add a scenario where the children's bindings and `For`/`Show` regions live under the component's owner.
4. **Migration.**
   - Move the sample to the fluent form.
   - Update 0002 so that fluent is the primary form and the lambda is the escape hatch.
   - Update the handoff.
   - Measure the bundle against `main`, which is expected to be identical.

## Open questions

Resolved in "Status". Still open, for later: typed style modifiers, and a platform-neutral attribute declaration (with Avalonia).
