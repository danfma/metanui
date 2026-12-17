namespace Metanui.Spike.Builders.Core;

/// <summary>Mounts a keyed collection of widgets with no wrapper element, preserving item state across updates.</summary>
internal sealed class ForWidget<T, TKey>(
    Func<IReadOnlyList<T>> items,
    Func<T, TKey> key,
    Func<T, Widget> item
) : Widget
    where TKey : notnull
{
    public override void Mount(MountContext context) => ListRegion.Start(context, items, key, item);
}
