namespace Metanui.Spike.Builders.Core;

/// <summary>Ambient mount target carrying the platform renderer, parent container, and optional insertion anchor.</summary>
public sealed class MountContext
{
    internal MountContext(
        IWidgetRenderer renderer,
        object parent,
        object? before,
        Fragment? collector
    )
    {
        Renderer = renderer;
        Parent = parent;
        Before = before;
        Collector = collector;
    }

    public IWidgetRenderer Renderer { get; }

    internal object Parent { get; }

    internal object? Before { get; }

    internal Fragment? Collector { get; }

    public MountContext ForChild(object childParent) => new(Renderer, childParent, null, null);

    internal MountContext ForRegion(object? before, Fragment collector) =>
        new(Renderer, Parent, before, collector);

    public void Insert(object node)
    {
        Renderer.Insert(Parent, node, Before);
        Collector?.Add(node);
    }

    internal void InsertRegion(Region region, object anchor)
    {
        Renderer.Insert(Parent, anchor, Before);
        Collector?.Add(region);
    }
}
