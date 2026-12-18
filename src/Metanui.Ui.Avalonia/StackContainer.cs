using Avalonia.Controls;
using Avalonia.Layout;
using AvaloniaBorder = Avalonia.Controls.Border;

namespace Metanui.Ui.Avalonia;

/// <summary>
/// Wraps an Avalonia <see cref="StackPanel" /> inside a <see cref="AvaloniaBorder" /> so padding,
/// border styling, and stack-wide cross-axis alignment work uniformly.
/// </summary>
internal sealed class StackContainer : AvaloniaBorder
{
    internal StackContainer(bool vertical, int spacing)
    {
        Panel = new StackPanel
        {
            Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal,
            Spacing = spacing,
        };

        Child = Panel;
    }

    internal StackPanel Panel { get; }

    internal Alignment CrossAlignment { get; private set; }

    internal void SetCrossAlignment(Alignment alignment)
    {
        CrossAlignment = alignment;

        foreach (var child in Panel.Children)
        {
            ApplyCrossAlignment(child);
        }
    }

    internal void ApplyCrossAlignment(Control child)
    {
        if (CrossAlignment == Alignment.Default || child is RegionAnchor)
        {
            return;
        }

        if (Panel.Orientation == Orientation.Vertical)
        {
            child.HorizontalAlignment = ToHorizontalAlignment(CrossAlignment);

            return;
        }

        child.VerticalAlignment = ToVerticalAlignment(CrossAlignment);
    }

    private static HorizontalAlignment ToHorizontalAlignment(Alignment alignment) =>
        alignment switch
        {
            Alignment.Start => HorizontalAlignment.Left,
            Alignment.Center => HorizontalAlignment.Center,
            Alignment.End => HorizontalAlignment.Right,
            Alignment.Stretch => HorizontalAlignment.Stretch,
            _ => HorizontalAlignment.Stretch,
        };

    private static VerticalAlignment ToVerticalAlignment(Alignment alignment) =>
        alignment switch
        {
            Alignment.Start => VerticalAlignment.Top,
            Alignment.Center => VerticalAlignment.Center,
            Alignment.End => VerticalAlignment.Bottom,
            Alignment.Stretch => VerticalAlignment.Stretch,
            _ => VerticalAlignment.Stretch,
        };
}
