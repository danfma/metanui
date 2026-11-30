using Metano.Annotations;
using Metanui.Reactive;
using Metanui.Ui;
using Metanui.Ui.Web;
using static Metanui.Ui.Web.Html;

namespace Metanui.Samples.Counter;

/// <summary>Adds counters on demand; each one keeps its state while others come and go.</summary>
/// <remarks><c>Build</c> is generated from <see cref="Render" /> (Metanui.Ui.Generators).</remarks>
public sealed partial class CounterList : Component<CounterList>
{
    private readonly Signal<IReadOnlyList<CounterEntry>> _entries = Reactivity.Signal<
        IReadOnlyList<CounterEntry>
    >([]);

    private int _nextId = 1;

    [Ignore] // Metano #856: until Ignore is inherited from Component.Render.
    protected override void Render()
    {
        using (Section(out var section))
        {
            section.ClassName = "counter-list";
            H2("Counters");
            P($"In list: {_entries.Value.Count}");

            using (Button(out var add))
            {
                add.TextContent = "Add counter";
                add.OnClick(AddCounter);
            }

            // A hint that exercises Show: a condition on reactive state becomes Show, which swaps
            // the branch when it changes.
            if (_entries.Value.Count == 0)
            {
                Span("No counters yet");
            }
            else
            {
                Span("Counters keep their own state");
            }

            foreach (var entry in _entries.Value.KeyedBy(entry => entry.Id))
            {
                Counter(label: $"#{entry.Id}", onRemove: () => RemoveCounter(entry.Id));
            }
        }
    }

    // Metano #782: local functions are not transpiled, so these are private methods.
    private void AddCounter()
    {
        var entry = new CounterEntry(_nextId);

        _nextId++;
        _entries.Update(list => [.. list, entry]);
    }

    private void RemoveCounter(int id) =>
        _entries.Update(list => [.. list.Where(entry => entry.Id != id)]);
}
