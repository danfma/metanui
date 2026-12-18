using Metanui.Reactive;

namespace Metanui.Bench.Browser;

/// <summary>Keyed row record with a reactive label signal for real-browser DOM benchmarking.</summary>
public sealed class BenchRow(int id, Signal<string> label)
{
    public int Id => id;

    public Signal<string> Label => label;
}
