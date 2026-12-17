namespace Metanui.Spike.Builders.Core;

/// <summary>A widget that mounts no nodes.</summary>
internal sealed class EmptyWidget : Widget
{
    internal static readonly EmptyWidget Instance = new();

    private EmptyWidget() { }

    public override void Mount(MountContext context) { }
}
