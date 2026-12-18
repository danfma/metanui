using Avalonia.Controls;

namespace Metanui.Ui.Avalonia;

/// <summary>Invisible, non-interactive control marking the end boundary of a dynamic region.</summary>
internal sealed class RegionAnchor : Control
{
    internal RegionAnchor()
    {
        IsVisible = false;
        IsHitTestVisible = false;
    }
}
