using Metanui.Reactive;

namespace Metanui.Spike.Builders.Core;

/// <summary>Manages the physical order and per-item disposal of a keyed <see cref="For{T, TKey}" /> region.</summary>
internal sealed class ListRegion(IWidgetRenderer renderer, object parent, object end)
    : Region(renderer, parent)
{
    private ListItem? _first;
    private ListItem? _last;
    private IReadOnlyList<ListItem>? _arranged;

    internal override object? FirstNode => _first is null ? end : _first.FirstNode;

    internal static void Start<T, TKey>(
        MountContext context,
        Func<IReadOnlyList<T>> items,
        Func<T, TKey> key,
        Func<T, Widget> renderItem
    )
        where TKey : notnull
    {
        var renderer = context.Renderer;
        var anchor = renderer.CreateAnchor();
        var list = new ListRegion(renderer, context.Parent, anchor);

        context.InsertRegion(list, anchor);
        Reactivity.OnCleanup(list.RemoveEnd);

        var mapped = Reactivity.Map(items, key, item => list.RenderItem(renderItem, item));

        Bindings.Fused(() => list.Arrange(mapped()));
    }

    internal override void MoveBefore(object? anchor)
    {
        for (var item = _first; item is not null; item = item.Next)
        {
            item.MoveBefore(anchor);
        }

        Renderer.Insert(Parent, end, anchor);
    }

    internal void Unlink(ListItem item)
    {
        if (!item.Linked)
        {
            return;
        }

        if (item.Previous is null)
        {
            _first = item.Next;
        }
        else
        {
            item.Previous.Next = item.Next;
        }

        if (item.Next is null)
        {
            _last = item.Previous;
        }
        else
        {
            item.Next.Previous = item.Previous;
        }

        item.Previous = null;
        item.Next = null;
        item.Linked = false;
    }

    private ListItem RenderItem<T>(Func<T, Widget> renderItem, T value)
    {
        var item = new ListItem(Renderer, Parent, Renderer.CreateAnchor(), this);

        Renderer.Insert(Parent, item.End!, end);
        Reactivity.OnCleanup(item.Discard);
        renderItem(value).Mount(new MountContext(Renderer, Parent, item.End, item));

        return item;
    }

    private void Arrange(IReadOnlyList<ListItem> items)
    {
        if (ReferenceEquals(items, _arranged))
        {
            return;
        }

        _arranged = items;

        ListItem? next = null;
        var inNewTail = true;

        for (var index = items.Count - 1; index >= 0; index--)
        {
            var item = items[index];

            inNewTail = inNewTail && !item.Linked;

            if (inNewTail)
            {
                LinkBefore(item, next);
            }
            else if (IsOutOfPlace(item, next))
            {
                item.MoveBefore(next is null ? end : next.FirstNode);
                Unlink(item);
                LinkBefore(item, next);
            }

            next = item;
        }
    }

    private void LinkBefore(ListItem item, ListItem? next)
    {
        var previous = next is null ? _last : next.Previous;

        item.Previous = previous;
        item.Next = next;
        item.Linked = true;

        if (previous is null)
        {
            _first = item;
        }
        else
        {
            previous.Next = item;
        }

        if (next is null)
        {
            _last = item;
        }
        else
        {
            next.Previous = item;
        }
    }

    private void RemoveEnd() => Renderer.Remove(Parent, end);

    private static bool IsOutOfPlace(ListItem item, ListItem? next) =>
        !item.Linked || item.Next != next;
}
