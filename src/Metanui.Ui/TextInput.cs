using Metanui.Reactive;

namespace Metanui.Ui;

/// <summary>A single-line text field supporting one-way or two-way value binding.</summary>
public sealed class TextInput(string placeholder = "") : ElementWidget
{
    private string _placeholder = placeholder;
    private string _value = "";
    private Func<string>? _valueBinding;
    private Action<string>? _onInput;
    private bool _disabled;
    private Func<bool>? _disabledBinding;

    public TextInput Placeholder(string placeholder)
    {
        _placeholder = placeholder;

        return this;
    }

    public TextInput Value(string value)
    {
        _value = value;
        _valueBinding = null;

        return this;
    }

    public TextInput BindValue(Signal<string> signal)
    {
        _valueBinding = () => signal.Value;
        _onInput = value => signal.Value = value;

        return this;
    }

    public TextInput BindValue(IReadable<string> source)
    {
        _valueBinding = () => source.Value;

        return this;
    }

    public TextInput OnInput(Action<string> handler)
    {
        _onInput = handler;

        return this;
    }

    public TextInput Disabled(bool disabled = true)
    {
        _disabled = disabled;
        _disabledBinding = null;

        return this;
    }

    public TextInput BindDisabled(IReadable<bool> source)
    {
        _disabledBinding = () => source.Value;

        return this;
    }

    public override void Mount(MountContext context)
    {
        var element = context.Renderer.CreateTextInput(_placeholder, _value, _disabled);
        var readValue = _valueBinding;

        if (readValue is not null)
        {
            Bindings.Fused(() => context.Renderer.SetTextInputValue(element, readValue()));
        }

        var readDisabled = _disabledBinding;

        if (readDisabled is not null)
        {
            Bindings.Fused(() => context.Renderer.SetTextInputDisabled(element, readDisabled()));
        }

        var onInput = _onInput;

        if (onInput is not null)
        {
            context.Renderer.OnTextInput(element, onInput);
        }

        FinishMount(context, element);
    }
}
