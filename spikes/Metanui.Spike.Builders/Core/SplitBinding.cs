namespace Metanui.Spike.Builders.Core;

/// <summary>Writes the first computed value and then skips consecutive equal values.</summary>
internal sealed class SplitBinding<T>(Action<T> write)
{
    private bool _hasWritten;

    internal void Apply(T value, T previous)
    {
        if (_hasWritten && EqualityComparer<T>.Default.Equals(value, previous))
        {
            return;
        }

        _hasWritten = true;
        write(value);
    }
}
