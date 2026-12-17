namespace Metanui.Spike.Builders.Core;

/// <summary>A sibling group of nodes that control-flow regions move together as a unit.</summary>
internal abstract class Region(IWidgetRenderer renderer, object parent)
{
    protected IWidgetRenderer Renderer => renderer;

    protected object Parent => parent;

    internal abstract object? FirstNode { get; }

    internal abstract void MoveBefore(object? anchor);
}
