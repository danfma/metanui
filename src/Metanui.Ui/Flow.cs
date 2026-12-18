using Metano.Annotations;
using Metanui.Reactive;
using Metanui.Ui.Regions;

namespace Metanui.Ui;

/// <summary>Platform control-flow factories meant for <c>using static Metanui.Ui.Flow;</c>.</summary>
[NoContainer]
public static class Flow
{
    public static Widget Empty() => EmptyWidget.Instance;

    public static Widget Group(params Widget[] children) => new GroupWidget(children);

    public static Widget Show(Func<bool> when, Func<Widget> then, Func<Widget>? otherwise = null) =>
        new ShowWidget(when, then, otherwise);

    public static Widget Show(
        IReadable<bool> source,
        Func<Widget> then,
        Func<Widget>? otherwise = null
    ) => new ShowWidget(() => source.Value, then, otherwise);

    public static Widget For<T, TKey>(
        IReadable<IReadOnlyList<T>> source,
        Func<T, TKey> key,
        Func<T, Widget> item
    )
        where TKey : notnull => new ForWidget<T, TKey>(() => source.Value, key, item);

    public static Widget For<T, TKey>(
        Func<IReadOnlyList<T>> items,
        Func<T, TKey> key,
        Func<T, Widget> item
    )
        where TKey : notnull => new ForWidget<T, TKey>(items, key, item);

    public static Widget For<T>(IReadable<IReadOnlyList<T>> source, Func<T, Widget> item)
        where T : notnull => new ForWidget<T, T>(() => source.Value, static entry => entry, item);

    public static Widget For<T>(Func<IReadOnlyList<T>> items, Func<T, Widget> item)
        where T : notnull => new ForWidget<T, T>(items, static entry => entry, item);
}
