using System.Text;
using Metanui.Ui.Generators.Equality;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Metanui.Ui.Generators.Pipeline;

/// <summary>
/// What a generator produces for one declaration: the partial it adds (null when the declaration
/// cannot get one) and the diagnostics it raised. Plain, comparable data: an edit that leaves it equal
/// emits nothing new.
/// </summary>
internal sealed record GeneratedUnit(
    string HintName,
    string? Source,
    EquatableArray<EquatableDiagnostic> Diagnostics
)
{
    public void Emit(SourceProductionContext output)
    {
        foreach (var diagnostic in Diagnostics)
        {
            output.ReportDiagnostic(diagnostic.ToDiagnostic());
        }

        if (Source is not null)
        {
            output.AddSource(HintName, SourceText.From(Source, Encoding.UTF8));
        }
    }
}
