namespace Metanui.Spike.Builders.Core;

/// <summary>Arranges child widgets horizontally with optional spacing.</summary>
public sealed class HStack(int spacing = 0) : ElementWidget
{
    private int _spacing = spacing;
    private Widget[] _children = [];

    public HStack Spacing(int spacing)
    {
        _spacing = spacing;

        return this;
    }

    public HStack Children(params Widget[] children)
    {
        _children = children;

        return this;
    }

    public override void Mount(MountContext context)
    {
        var element = context.Renderer.CreateStack(vertical: false, _spacing);
        var childContext = context.ForChild(element);

        foreach (var child in _children)
        {
            child.Mount(childContext);
        }

        FinishMount(context, element);
    }
}
