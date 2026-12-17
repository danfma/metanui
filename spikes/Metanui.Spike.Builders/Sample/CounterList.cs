using Metanui.Reactive;
using Metanui.Spike.Builders.Core;
using Metanui.Spike.Builders.Web;
using static Metanui.Spike.Builders.Core.Flow;

namespace Metanui.Spike.Builders.Sample;

/// <summary>Dynamic keyed list of counters with a toggleable grid summary and branch hint.</summary>
public sealed class CounterList : Component
{
    private readonly Signal<IReadOnlyList<CounterEntry>> _entries;
    private readonly Signal<bool> _showSummary;
    private readonly Computed<int> _count;
    private int _nextId = 1;

    public CounterList()
    {
        _entries = Reactivity.Signal<IReadOnlyList<CounterEntry>>([]);
        _showSummary = Reactivity.Signal(true);
        _count = Reactivity.Computed(() => _entries.Value.Count);
    }

    protected override Widget Build() =>
        new VStack(spacing: 8)
            .Class("counter-list")
            .Html(el => el.SetAttribute("data-testid", "counter-list"))
            .Children(
                new Label("Counters").FontSize(20).Bold(),
                new HStack(spacing: 6)
                    .AlignCenter()
                    .Children(
                        new Checkbox("Show summary").BindChecked(_showSummary),
                        new Label("Show summary")
                    ),
                new Grid(rows: "Auto, Auto", columns: "Auto, *", spacing: 8)
                    .BindVisible(_showSummary)
                    .Html(el => el.SetAttribute("data-testid", "summary-grid"))
                    .Children(
                        new Label("Summary:").Bold().Row(0).Column(0),
                        new Label().BindText(_count, n => $"In list: {n}").Row(0).Column(1),
                        new Label("State:").Row(1).Column(0),
                        new Label("Keyed items").Row(1).Column(1)
                    ),
                new Button("Add counter").OnClick(AddCounter),
                Show(
                    () => _entries.Value.Count == 0,
                    then: () => new Label("No counters yet"),
                    otherwise: () => new Label("Counters keep their own state")
                ),
                For(
                    _entries,
                    key: entry => entry.Id,
                    item: entry =>
                        new Counter($"#{entry.Id}").OnRemove(() => RemoveCounter(entry.Id))
                )
            );

    private void AddCounter()
    {
        var entry = new CounterEntry(_nextId);

        _nextId++;
        _entries.Update(list => [.. list, entry]);
    }

    private void RemoveCounter(int id) =>
        _entries.Update(list => [.. list.Where(entry => entry.Id != id)]);
}
