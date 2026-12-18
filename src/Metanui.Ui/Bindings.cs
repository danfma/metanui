using Metano.Annotations;
using Metanui.Reactive;
using Metanui.Ui.Binding;

namespace Metanui.Ui;

/// <summary>Reactive property bindings backed by <see cref="Reactivity.Effect{T}" />.</summary>
[NoContainer]
public static class Bindings
{
    public static IDisposable Fused(Action write) =>
        Reactivity.Effect(
            () =>
            {
                write();

                return true;
            },
            NoApply
        );

    public static IDisposable Split<T>(Func<T> compute, Action<T> apply) =>
        Reactivity.Effect(compute, new SplitBinding<T>(apply).Apply);

    private static void NoApply(bool current, bool previous) { }
}
