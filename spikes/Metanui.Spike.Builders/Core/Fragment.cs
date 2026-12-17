namespace Metanui.Spike.Builders.Core;

/// <summary>Records the top-level nodes and nested regions mounted in a scope so they can move or be removed together.</summary>
internal class Fragment(IWidgetRenderer renderer, object parent, object? end)
    : Region(renderer, parent)
{
    private readonly List<object> _parts = [];

    internal object? End => end;

    internal override object? FirstNode => _parts.Count == 0 ? end : FirstNodeOf(_parts[0]);

    internal void Add(object part) => _parts.Add(part);

    internal override void MoveBefore(object? anchor)
    {
        foreach (var part in _parts)
        {
            if (part is Region region)
            {
                region.MoveBefore(anchor);
            }
            else
            {
                Renderer.Insert(Parent, part, anchor);
            }
        }

        if (end is not null)
        {
            Renderer.Insert(Parent, end, anchor);
        }
    }

    internal void Remove()
    {
        foreach (var part in _parts)
        {
            if (part is not Region)
            {
                Renderer.Remove(Parent, part);
            }
        }

        if (end is not null)
        {
            Renderer.Remove(Parent, end);
        }
    }

    private static object? FirstNodeOf(object part) =>
        part is Region region ? region.FirstNode : part;
}
