using Avalonia.Controls;
using AvaloniaBorder = Avalonia.Controls.Border;
using AvaloniaGrid = Avalonia.Controls.Grid;

namespace Metanui.Ui.Avalonia;

/// <summary>
/// Wraps an Avalonia <see cref="AvaloniaGrid" /> inside a <see cref="AvaloniaBorder" /> so
/// padding and background work consistently alongside row/column track definitions.
/// </summary>
internal sealed class GridContainer : AvaloniaBorder
{
    internal GridContainer(string? rows, string? columns, int spacing)
    {
        Grid = new AvaloniaGrid { RowSpacing = spacing, ColumnSpacing = spacing };

        if (!string.IsNullOrWhiteSpace(rows))
        {
            Grid.RowDefinitions = RowDefinitions.Parse(NormalizeDefinitions(rows));
        }

        if (!string.IsNullOrWhiteSpace(columns))
        {
            Grid.ColumnDefinitions = ColumnDefinitions.Parse(NormalizeDefinitions(columns));
        }

        Child = Grid;
    }

    internal AvaloniaGrid Grid { get; }

    private static string NormalizeDefinitions(string spec)
    {
        var parts = spec.Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
        );

        var normalized = new string[parts.Length];

        for (var index = 0; index < parts.Length; index++)
        {
            var token = parts[index];

            normalized[index] = string.Equals(token, "auto", StringComparison.OrdinalIgnoreCase)
                ? "Auto"
                : token;
        }

        return string.Join(", ", normalized);
    }
}
