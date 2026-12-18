namespace Metanui.Ui.Scenarios.Fakes;

/// <summary>
/// Fake widget renderer tracking structural operations, moves, and layout application calls.
/// </summary>
public sealed class FakeWidgetRenderer : IWidgetRenderer
{
    public int Moves { get; private set; }

    public int ApplyLayoutCalls { get; private set; }

    public object CreateAnchor() => new FakeAnchor();

    public void Insert(object parent, object node, object? before)
    {
        var child = (FakeNode)node;

        if (child.Parent is not null)
        {
            Moves++;
        }

        ((FakeElement)parent).InsertBefore(child, (FakeNode?)before);
    }

    public void Remove(object parent, object node)
    {
        var child = (FakeNode)node;

        if (child.Parent != parent)
        {
            throw new InvalidOperationException("The node to remove is not a child of the parent.");
        }

        ((FakeElement)parent).RemoveChild(child);
    }

    public object CreateStack(bool vertical, int spacing) =>
        new FakeElement(vertical ? "vstack" : "hstack") { Vertical = vertical, Spacing = spacing };

    public object CreateGrid(string? rows, string? columns, int spacing) =>
        new FakeElement("grid")
        {
            Rows = rows,
            Columns = columns,
            Spacing = spacing,
        };

    public object CreateBorder(int borderWidth, string? borderColor, int cornerRadius) =>
        new FakeElement("border")
        {
            BorderWidth = borderWidth,
            BorderColor = borderColor,
            CornerRadius = cornerRadius,
        };

    public object CreateLabel(string text, int fontSize, bool bold) =>
        new FakeElement("label")
        {
            Text = text,
            FontSize = fontSize,
            Bold = bold,
        };

    public void SetLabelText(object node, string value) => ((FakeElement)node).Text = value;

    public object CreateButton(string text, bool disabled) =>
        new FakeElement("button") { Text = text, Disabled = disabled };

    public void SetButtonText(object node, string value) => ((FakeElement)node).Text = value;

    public void SetButtonDisabled(object node, bool disabled) =>
        ((FakeElement)node).Disabled = disabled;

    public void OnButtonClick(object node, Action handler) =>
        ((FakeElement)node).ClickHandler = handler;

    public object CreateTextInput(string placeholder, string value, bool disabled) =>
        new FakeElement("input")
        {
            Placeholder = placeholder,
            Value = value,
            Disabled = disabled,
        };

    public void SetTextInputValue(object node, string value) => ((FakeElement)node).Value = value;

    public void SetTextInputDisabled(object node, bool disabled) =>
        ((FakeElement)node).Disabled = disabled;

    public void OnTextInput(object node, Action<string> handler) =>
        ((FakeElement)node).InputHandler = handler;

    public object CreateCheckbox(string label, bool isChecked) =>
        new FakeElement("checkbox") { Text = label, Checked = isChecked };

    public void SetCheckboxChecked(object node, bool value) => ((FakeElement)node).Checked = value;

    public void OnCheckboxChanged(object node, Action<bool> handler) =>
        ((FakeElement)node).ChangedHandler = handler;

    public void ApplyLayout(object node, ElementStyle style)
    {
        ApplyLayoutCalls++;
        ((FakeElement)node).Style = style;
    }

    public void SetVisible(object node, bool visible) => ((FakeElement)node).Visible = visible;
}
