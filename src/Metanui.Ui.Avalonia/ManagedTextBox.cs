using Avalonia.Controls;

namespace Metanui.Ui.Avalonia;

/// <summary>Avalonia text box listening to <see cref="TextBox.TextProperty" /> while suppressing echoes on programmatic updates.</summary>
internal sealed class ManagedTextBox : TextBox
{
    private bool _suppressNotification;

    protected override Type StyleKeyOverride => typeof(TextBox);

    internal void SetValueSilently(string value)
    {
        if ((Text ?? "") == value)
        {
            return;
        }

        _suppressNotification = true;

        try
        {
            Text = value;
        }
        finally
        {
            _suppressNotification = false;
        }
    }

    internal void ListenInput(Action<string> handler) =>
        PropertyChanged += (_, args) =>
        {
            if (!_suppressNotification && args.Property == TextProperty)
            {
                handler(Text ?? "");
            }
        };
}
