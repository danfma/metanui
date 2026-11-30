using Microsoft.CodeAnalysis;

namespace Metanui.Ui.Generators.Equality;

/// <summary>
/// A diagnostic held as plain data, so the pipeline value that carries it can be compared (a
/// <see cref="Diagnostic" /> holds a <see cref="Location" /> tied to one compilation).
/// </summary>
internal sealed record EquatableDiagnostic(
    DiagnosticDescriptor Descriptor,
    SourceSpot? Spot,
    EquatableArray<string> Arguments
)
{
    public static EquatableDiagnostic Create(
        DiagnosticDescriptor descriptor,
        SyntaxNodeOrToken at,
        params string[] arguments
    ) => new(descriptor, SourceSpot.From(at.GetLocation()), new([.. arguments]));

    public Diagnostic ToDiagnostic() =>
        Diagnostic.Create(Descriptor, Spot?.ToLocation() ?? Location.None, [.. Arguments]);
}
