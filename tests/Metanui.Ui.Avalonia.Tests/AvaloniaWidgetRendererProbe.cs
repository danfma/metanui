using Avalonia.Controls;
using Avalonia.Interactivity;
using Metanui.Ui.Scenarios.RendererContract;
using AvaloniaButton = Avalonia.Controls.Button;
using AvaloniaCheckBox = Avalonia.Controls.CheckBox;

namespace Metanui.Ui.Avalonia.Tests;

internal sealed class AvaloniaWidgetRendererProbe : IWidgetRendererProbe
{
    public object CreateParent() => new Panel();

    public int ChildCount(object parent) => ((Panel)parent).Children.Count;

    public object ChildAt(object parent, int index) => ((Panel)parent).Children[index];

    public bool IsAnchor(object node) => AvaloniaWidgetRenderer.IsAnchor(node);

    public string LabelText(object label) => ((TextBlock)label).Text ?? "";

    public string ButtonText(object button) => ((AvaloniaButton)button).Content?.ToString() ?? "";

    public bool ButtonDisabled(object button) => !((AvaloniaButton)button).IsEnabled;

    public void TriggerClick(object button) =>
        ((AvaloniaButton)button).RaiseEvent(new RoutedEventArgs(AvaloniaButton.ClickEvent));

    public string InputValue(object input) => ((TextBox)input).Text ?? "";

    public bool InputDisabled(object input) => !((TextBox)input).IsEnabled;

    public void TriggerInput(object input, string value) => ((TextBox)input).Text = value;

    public bool CheckboxChecked(object checkbox) => ((AvaloniaCheckBox)checkbox).IsChecked ?? false;

    public void TriggerCheckbox(object checkbox, bool isChecked) =>
        ((AvaloniaCheckBox)checkbox).IsChecked = isChecked;

    public bool IsVisible(object element) => ((Control)element).IsVisible;
}
