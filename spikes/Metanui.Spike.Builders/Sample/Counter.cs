using Metanui.Reactive;
using Metanui.Spike.Builders.Core;
using Metanui.Spike.Builders.Web;
using static Metanui.Spike.Builders.Core.Flow;

namespace Metanui.Spike.Builders.Sample;

/// <summary>One counter row with its own local signal and optional remove callback.</summary>
public sealed class Counter(string label = "") : Component
{
    private string _label = label;
    private Func<string>? _labelBinding;
    private Action? _onRemove;

    public Counter Label(string label)
    {
        _label = label;
        _labelBinding = null;

        return this;
    }

    public Counter BindLabel(IReadable<string> source)
    {
        _labelBinding = () => source.Value;

        return this;
    }

    public Counter BindLabel(Func<string> read)
    {
        _labelBinding = read;

        return this;
    }

    public Counter OnRemove(Action handler)
    {
        _onRemove = handler;

        return this;
    }

    protected override Widget Build()
    {
        var count = Reactivity.Signal(0);

        return new HStack(spacing: 8)
            .AlignCenter()
            .Class("counter")
            .Children(
                new Label().BindText(() => $"{ReadLabel()}: {count.Value}"),
                new Button("-1").OnClick(() => count.Update(c => c - 1)),
                new Button("+1").OnClick(() => count.Update(c => c + 1)),
                _onRemove is not null ? new Button("remove").OnClick(_onRemove) : Empty()
            );
    }

    private string ReadLabel() => _labelBinding is not null ? _labelBinding() : _label;
}
