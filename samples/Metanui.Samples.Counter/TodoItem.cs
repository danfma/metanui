using Metanui.Reactive;

namespace Metanui.Samples.Counter;

/// <summary>A to-do entry: its text is fixed, whether it is done changes.</summary>
public sealed class TodoItem(int id, string text)
{
    public int Id { get; } = id;

    public string Text { get; } = text;

    public Signal<bool> Done { get; } = Reactivity.Signal(false);
}
