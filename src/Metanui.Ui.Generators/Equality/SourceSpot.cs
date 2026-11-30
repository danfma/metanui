using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Metanui.Ui.Generators.Equality;

/// <summary>Where a diagnostic points, as plain data.</summary>
internal sealed record SourceSpot(string FilePath, TextSpan Span, LinePositionSpan Lines)
{
    public static SourceSpot? From(Location? location) =>
        location?.SourceTree is { } tree
            ? new SourceSpot(tree.FilePath, location.SourceSpan, location.GetLineSpan().Span)
            : null;

    public Location ToLocation() => Location.Create(FilePath, Span, Lines);
}
