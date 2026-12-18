namespace Metanui.Ui.Regions;

/// <summary>Mounts multiple sibling widgets directly into the parent context with no wrapper element.</summary>
internal sealed class GroupWidget(Widget[] children) : Widget
{
    public override void Mount(MountContext context)
    {
        foreach (var child in children)
        {
            child.Mount(context);
        }
    }
}
