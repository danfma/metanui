using Avalonia.Controls;
using AvaloniaCheckBox = Avalonia.Controls.CheckBox;

namespace Metanui.Ui.Avalonia;

/// <summary>Avalonia check box suppressing change notifications during programmatic updates.</summary>
internal sealed class ManagedCheckBox : AvaloniaCheckBox
{
    private bool _suppressNotification;

    protected override Type StyleKeyOverride => typeof(AvaloniaCheckBox);

    internal void SetCheckedSilently(bool value)
    {
        if ((IsChecked ?? false) == value)
        {
            return;
        }

        _suppressNotification = true;

        try
        {
            IsChecked = value;
        }
        finally
        {
            _suppressNotification = false;
        }
    }

    internal void ListenChanged(Action<bool> handler) =>
        IsCheckedChanged += (_, _) =>
        {
            if (!_suppressNotification)
            {
                handler(IsChecked ?? false);
            }
        };
}
