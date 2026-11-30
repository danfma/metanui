using Metano.Annotations;

namespace Metanui.Ui;

/// <summary>
/// Keys for a <c>foreach</c> in <c>Render</c>. Its own class, not <see cref="View" />: an extension
/// member makes Metano emit its class as module functions (Metano #858).
/// </summary>
[Ignore]
public static class RenderKeys
{
    /// <summary>
    /// Keys the items of a <c>foreach</c> in <c>Render</c> by <paramref name="key" />
    /// (<c>foreach (var entry in entries.Value.KeyedBy(entry =&gt; entry.Id))</c>): the generator emits
    /// <see cref="View.For{T, TKey}" /> with that key. Without it, the item itself is the key.
    /// </summary>
    /// <remarks>
    /// The source must be an <see cref="IReadOnlyList{T}" />, as <see cref="View.For{T, TKey}" /> takes.
    /// An extension method, so it is in scope through <c>using Metanui.Ui;</c>, not
    /// <c>using static Metanui.Ui.View;</c>.
    /// </remarks>
    /// <exception cref="RenderOnlyException">Always: it only exists for the generator to read.</exception>
    [RenderOnly]
    public static IReadOnlyList<T> KeyedBy<T, TKey>(this IReadOnlyList<T> items, Func<T, TKey> key)
        where TKey : notnull => throw new RenderOnlyException();
}
