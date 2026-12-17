using Metanui.Reactive;

namespace Metanui.Spike.Builders.Core;

/// <summary>Displays static or reactively bound text.</summary>
public sealed class Label(string text = "") : ElementWidget
{
    private string _text = text;
    private Func<string>? _textBinding;
    private int? _fontSize;
    private bool _bold;

    public Label Text(string value)
    {
        _text = value;
        _textBinding = null;

        return this;
    }

    public Label BindText(IReadable<string> source)
    {
        _textBinding = () => source.Value;

        return this;
    }

    public Label BindText<T>(IReadable<T> source, Func<T, string> format)
    {
        _textBinding = () => format(source.Value);

        return this;
    }

    public Label BindText(Func<string> read)
    {
        _textBinding = read;

        return this;
    }

    public Label FontSize(int size)
    {
        _fontSize = size;

        return this;
    }

    public Label Bold(bool bold = true)
    {
        _bold = bold;

        return this;
    }

    public override void Mount(MountContext context)
    {
        var element = context.Renderer.CreateLabel(_text, _fontSize, _bold);

        if (_textBinding is not null)
        {
            var read = _textBinding;

            Bindings.Fused(() => context.Renderer.SetLabelText(element, read()));
        }

        FinishMount(context, element);
    }
}
