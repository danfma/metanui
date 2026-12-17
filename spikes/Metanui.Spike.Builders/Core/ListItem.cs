namespace Metanui.Spike.Builders.Core;

/// <summary>One mounted item of a <see cref="For{T, TKey}" /> list, linked in physical DOM order.</summary>
internal sealed class ListItem(IWidgetRenderer renderer, object parent, object end, ListRegion list)
    : Fragment(renderer, parent, end)
{
    internal ListItem? Previous;
    internal ListItem? Next;
    internal bool Linked;

    internal void Discard()
    {
        list.Unlink(this);
        Remove();
    }
}
