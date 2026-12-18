using Metanui.Reactive;

namespace Metanui.Ui;

/// <summary>An interactive button with static or bound text, disabled state, and a click handler.</summary>
public sealed class Button(string text = "") : ElementWidget
{
    private string _text = text;
    private Func<string>? _textBinding;
    private bool _disabled;
    private Func<bool>? _disabledBinding;
    private Action? _onClick;

    public Button Text(string value)
    {
        _text = value;
        _textBinding = null;

        return this;
    }

    public Button BindText(IReadable<string> source)
    {
        _textBinding = () => source.Value;

        return this;
    }

    public Button BindText<T>(IReadable<T> source, Func<T, string> format)
    {
        _textBinding = () => format(source.Value);

        return this;
    }

    public Button BindText(Func<string> read)
    {
        _textBinding = read;

        return this;
    }

    public Button Disabled(bool disabled = true)
    {
        _disabled = disabled;
        _disabledBinding = null;

        return this;
    }

    public Button BindDisabled(IReadable<bool> source)
    {
        _disabledBinding = () => source.Value;

        return this;
    }

    public Button BindDisabled(Func<bool> read)
    {
        _disabledBinding = read;

        return this;
    }

    public Button OnClick(Action handler)
    {
        _onClick = handler;

        return this;
    }

    public override void Mount(MountContext context)
    {
        var element = context.Renderer.CreateButton(_text, _disabled);
        var readText = _textBinding;

        if (readText is not null)
        {
            Bindings.Fused(() => context.Renderer.SetButtonText(element, readText()));
        }

        var readDisabled = _disabledBinding;

        if (readDisabled is not null)
        {
            Bindings.Fused(() => context.Renderer.SetButtonDisabled(element, readDisabled()));
        }

        var onClick = _onClick;

        if (onClick is not null)
        {
            context.Renderer.OnButtonClick(element, onClick);
        }

        FinishMount(context, element);
    }
}
