namespace Metanui.Spike.Builders.Core;

/// <summary>Arranges child widgets in rows and columns defined by track specs (<c>Auto</c>, <c>*</c>, pixels).</summary>
public sealed class Grid(string? rows = null, string? columns = null, int spacing = 0)
    : ElementWidget
{
    private string? _rows = rows;
    private string? _columns = columns;
    private int _spacing = spacing;
    private Widget[] _children = [];

    public Grid Rows(string rows)
    {
        _rows = rows;

        return this;
    }

    public Grid Columns(string columns)
    {
        _columns = columns;

        return this;
    }

    public Grid Spacing(int spacing)
    {
        _spacing = spacing;

        return this;
    }

    public Grid Children(params Widget[] children)
    {
        _children = children;

        return this;
    }

    public override void Mount(MountContext context)
    {
        var element = context.Renderer.CreateGrid(_rows, _columns, _spacing);
        var childContext = context.ForChild(element);

        foreach (var child in _children)
        {
            child.Mount(childContext);
        }

        FinishMount(context, element);
    }
}
