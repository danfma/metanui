using Metanui.Ui.Generators.Equality;

namespace Metanui.Ui.Generators.Pipeline;

/// <summary>
/// What the generator produces for one component: the partial holding its <c>Build</c> (null when
/// the component cannot get one) and the diagnostics its <c>Render</c> raised. Plain, comparable
/// data: an edit that leaves it equal emits nothing new.
/// </summary>
internal sealed record RenderUnit(
    string HintName,
    string? Source,
    EquatableArray<EquatableDiagnostic> Diagnostics
);
