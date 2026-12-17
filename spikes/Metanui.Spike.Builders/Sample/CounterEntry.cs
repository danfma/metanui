namespace Metanui.Spike.Builders.Sample;

/// <summary>Identifies one entry inside <see cref="CounterList" />.</summary>
public sealed class CounterEntry(int id)
{
    public int Id { get; } = id;
}
