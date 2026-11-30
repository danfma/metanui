using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Metanui.Ui.Generators.Equality;

/// <summary>
/// An immutable array compared by its items, so a pipeline value holding one caches when its items
/// are equal (<see cref="ImmutableArray{T}" /> compares by reference).
/// </summary>
internal readonly struct EquatableArray<T>(ImmutableArray<T> items)
    : IEquatable<EquatableArray<T>>,
        IEnumerable<T>
    where T : IEquatable<T>
{
    private readonly ImmutableArray<T> _items = items;

    public int Count => _items.IsDefault ? 0 : _items.Length;

    public bool Equals(EquatableArray<T> other) => this.SequenceEqual(other);

    public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

    // netstandard2.0 has no HashCode: the classic odd-prime combine.
    public override int GetHashCode()
    {
        const int seed = 17;
        const int multiplier = 31;

        var hash = seed;

        foreach (var item in this)
        {
            hash = (hash * multiplier) + item.GetHashCode();
        }

        return hash;
    }

    public IEnumerator<T> GetEnumerator() =>
        (_items.IsDefault ? ImmutableArray<T>.Empty : _items).AsEnumerable().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
