namespace Metanui.Spike.Builders.Core;

/// <summary>Platform renderer port implemented by each target (Web DOM, Avalonia, etc.).</summary>
public interface IWidgetRenderer
{
    object CreateAnchor();

    void Insert(object parent, object node, object? before);

    void Remove(object parent, object node);

    object CreateStack(bool vertical, int spacing);

    object CreateGrid(string? rows, string? columns, int spacing);

    object CreateBorder(int borderWidth, string? borderColor, int cornerRadius);

    object CreateLabel(string text, int? fontSize, bool bold);

    void SetLabelText(object node, string value);

    object CreateButton(string text, bool disabled);

    void SetButtonText(object node, string value);

    void SetButtonDisabled(object node, bool disabled);

    void OnButtonClick(object node, Action handler);

    object CreateTextInput(string placeholder, string value, bool disabled);

    void SetTextInputValue(object node, string value);

    void SetTextInputDisabled(object node, bool disabled);

    void OnTextInput(object node, Action<string> handler);

    object CreateCheckbox(string label, bool isChecked);

    void SetCheckboxChecked(object node, bool value);

    void OnCheckboxChanged(object node, Action<bool> handler);

    void ApplyLayout(object node, ElementStyle style);

    void SetVisible(object node, bool visible);
}
