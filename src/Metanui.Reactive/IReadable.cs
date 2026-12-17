namespace Metanui.Reactive;

/// <summary>
/// A reactive value that can be read: a <see cref="Signal{T}" /> or a <see cref="Computed{T}" />.
/// Covariant, so a <c>Signal&lt;string&gt;</c> is an <c>IReadable&lt;string?&gt;</c> and an
/// <c>IReadable&lt;object&gt;</c>.
/// </summary>
/// <typeparam name="T">The value type.</typeparam>
public interface IReadable<out T>
{
    /// <summary>The current value; inside a tracking scope, also subscribes the current observer.</summary>
    T Value { get; }

    /// <summary>The current value, without subscribing the current observer.</summary>
    T Peek();
}
