using Metanui.Reactive;

namespace Metanui.Spike.Builders.Core;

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

    public Checkbox OnChanged(Action<bool> handler)
    {
        _onChanged = handler;

        return this;
    }

    public override void Mount(MountContext context)
    {
        var element = context.Renderer.CreateCheckbox(_label, _checked);

        if (_checkedBinding is not null)
        {
            var readChecked = _checkedBinding;

            Bindings.Fused(() => context.Renderer.SetCheckboxChecked(element, readChecked()));
        }

        if (_onChanged is not null)
        {
            context.Renderer.OnCheckboxChanged(element, _onChanged);
        }

        FinishMount(context, element);
    }
}
