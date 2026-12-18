using Metanui.Reactive;

namespace Metanui.Ui;

/// <summary>A toggleable checkbox supporting one-way or two-way checked binding.</summary>
public sealed class Checkbox(string label = "") : ElementWidget
{
    private readonly string _label = label;
    private bool _checked;
    private Func<bool>? _checkedBinding;
    private Action<bool>? _onChanged;

    public Checkbox Checked(bool isChecked)
    {
        _checked = isChecked;
        _checkedBinding = null;

        return this;
    }

    public Checkbox BindChecked(Signal<bool> signal)
    {
        _checkedBinding = () => signal.Value;
        _onChanged = isChecked => signal.Value = isChecked;

        return this;
    }

    public Checkbox BindChecked(IReadable<bool> source)
    {
        _checkedBinding = () => source.Value;

        return this;
    }

    public Checkbox OnChanged(Action<bool> handler)
    {
        _onChanged = handler;

        return this;
    }

    public override void Mount(MountContext context)
    {
        var element = context.Renderer.CreateCheckbox(_label, _checked);
        var readChecked = _checkedBinding;

        if (readChecked is not null)
        {
            Bindings.Fused(() => context.Renderer.SetCheckboxChecked(element, readChecked()));
        }

        var onChanged = _onChanged;

        if (onChanged is not null)
        {
            context.Renderer.OnCheckboxChanged(element, onChanged);
        }

        FinishMount(context, element);
    }
}
