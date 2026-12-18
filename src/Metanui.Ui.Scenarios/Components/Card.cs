using Metanui.Reactive;

namespace Metanui.Ui.Scenarios.Components;

/// <summary>Sample test component with static or live title binding and child composition.</summary>
internal sealed class Card : Component
{
    private string _title = "";
    private Func<string>? _titleBinding;
    private Widget[] _children = [];

    internal Card Title(string title)
    {
        _title = title;
        _titleBinding = null;

        return this;
    }

    internal Card BindTitle(IReadable<string> source)
    {
        _titleBinding = () => source.Value;

        return this;
    }

    internal Card BindTitle(Func<string> read)
    {
        _titleBinding = read;

        return this;
    }

    internal Card Children(params Widget[] children)
    {
        _children = children;

        return this;
    }

    protected override Widget Build()
    {
        var label = new Label(_title);
        var read = _titleBinding;

        if (read is not null)
        {
            label.BindText(read);
        }

        return new VStack().Children([label, .. _children]);
    }
}
