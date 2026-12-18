namespace Metanui.Ui.Regions;

/// <summary>One mounted item of a keyed <see cref="Flow" /> list, linked in physical node order.</summary>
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
